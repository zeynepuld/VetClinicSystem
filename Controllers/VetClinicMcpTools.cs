// MCP sunucusunun araclari (tool). adres: /mcp, giris zorunlu (Authorization: Bearer <token>, token: POST api/auth/token)
// araclar giris yapmis kullanici adina calisir. kullanici ve rolu token'dan gelir, istemci gonderemez
//   whoami                -> giris yapan kullanici ve rolu
//   list_treatments       -> tum islemler (her rol). istege bagli maxPrice
//   list_vets             -> veterinerler ve yaptiklari islemler (her rol). istege bagli treatmentId
//   list_my_pets          -> Admin ve Veterinarian tum hayvanlar, Member sadece kendi hayvanlari (sitedeki kural)
//   list_my_appointments  -> Admin hepsi, Veterinarian kendi randevulari, Member kendi hayvanlarinin randevulari
// tum kurallar servislerdedir, araclar sadece servisi cagirir ve DTO dondurur (REST API controller'lari gibi)
// hata durumunda McpException atilir: mesaji istemciye hata sonucu (isError) olarak gider
using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[McpServerToolType]
public class VetClinicMcpTools
{
    private readonly ITreatmentService _treatmentService;
    private readonly IVetService _vetService;
    private readonly IPetService _petService;
    private readonly IAppointmentService _appointmentService;
    private readonly UserManager<AppUser> _userManager;
    private readonly IHttpContextAccessor _httpContextAccessor;

    // sinif her arac cagrisinda yeniden olusturulur, servisler o istegin kapsamindan (scope) gelir
    public VetClinicMcpTools(ITreatmentService treatmentService, IVetService vetService, IPetService petService,
        IAppointmentService appointmentService, UserManager<AppUser> userManager, IHttpContextAccessor httpContextAccessor)
    {
        _treatmentService = treatmentService;
        _vetService = vetService;
        _petService = petService;
        _appointmentService = appointmentService;
        _userManager = userManager;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "whoami", ReadOnly = true)]
    [Description("Giris yapan kullanicinin adini, e-postasini ve rolunu (Admin, Veterinarian, Member) dondurur.")]
    public async Task<object> WhoAmI()
    {
        var user = await _userManager.GetUserAsync(CurrentUser());
        if (user == null)
        {
            throw new McpException("Kullanici bulunamadi. Yeni token alin.");
        }

        return new
        {
            user.FullName,
            user.Email,
            Role = CurrentRole()
        };
    }

    [McpServerTool(Name = "list_treatments", ReadOnly = true)]
    [Description("Klinikteki islemleri (muayene, asi vb.) sure ve ucretleriyle, ada gore sirali listeler.")]
    public async Task<List<TreatmentDto>> ListTreatments(
        [Description("Istege bagli: sadece bu ucret ve altindaki islemler (TL)")] decimal? maxPrice = null)
    {
        // servis ada gore sirali getirir, sira korunur
        var treatments = await _treatmentService.GetAllAsync();

        return treatments
            .Where(t => maxPrice == null || t.Price <= maxPrice)
            .Select(TreatmentDto.From)
            .ToList();
    }

    [McpServerTool(Name = "list_vets", ReadOnly = true)]
    [Description("Veterinerleri ve yaptiklari islemleri listeler. Randevu icin vetId buradan alinir.")]
    public async Task<List<VetDto>> ListVets(
        [Description("Istege bagli: sadece bu islemi yapan veterinerler (list_treatments'taki Id)")] int? treatmentId = null)
    {
        // servis veterinerleri islemleriyle ve ada gore sirali getirir
        var vets = await _vetService.GetAllAsync();

        return vets
            .Where(v => treatmentId == null || v.Treatments.Any(t => t.Id == treatmentId))
            .Select(VetDto.From)
            .ToList();
    }

    [McpServerTool(Name = "list_my_pets", ReadOnly = true)]
    [Description("Kullanicinin gorebildigi evcil hayvanlari ada gore listeler. Member sadece kendi hayvanlarini, " +
                 "Admin ve Veterinarian tum hayvanlari gorur. Randevu icin petId buradan alinir.")]
    public async Task<List<PetDto>> ListMyPets()
    {
        // gorme kurali IPetService ile ayni: Admin ve Veterinarian hepsi, Member kendi hayvanlari, rolsuz hicbiri
        var pets = CurrentRole() switch
        {
            "Admin" or "Veterinarian" => await _petService.GetAllAsync(),
            "Member" => await _petService.GetByOwnerAsync(CurrentUserId()),
            _ => new List<Pet>()
        };

        return pets.Select(PetDto.From).ToList();
    }

    [McpServerTool(Name = "list_my_appointments", ReadOnly = true)]
    [Description("Kullanicinin gorebildigi randevulari baslangic zamanina gore listeler. Member kendi hayvanlarinin, " +
                 "Veterinarian kendi randevularini, Admin tum randevulari gorur.")]
    public async Task<List<AppointmentDto>> ListMyAppointments(
        [Description("Istege bagli durum: Pending, Approved, Rejected, Completed veya Cancelled")] string? state = null,
        [Description("Istege bagli baslangic tarihi (yyyy-MM-dd), bu gun dahil")] string? from = null,
        [Description("Istege bagli bitis tarihi (yyyy-MM-dd), bu gun dahil")] string? to = null)
    {
        var fromDate = ParseOptionalDate(from, "from");
        var toDate = ParseOptionalDate(to, "to");

        // durum metin olarak gelir; gecersiz deger REST API'deki gibi hata olur (sayi da kabul edilmez)
        AppointmentState? stateFilter = null;
        if (!string.IsNullOrWhiteSpace(state))
        {
            if (!Enum.TryParse<AppointmentState>(state, ignoreCase: true, out var parsed)
                || !Enum.IsDefined(parsed) || int.TryParse(state, out _))
            {
                throw new McpException($"'{state}' gecersiz durum. Gecerli degerler: " +
                    string.Join(", ", Enum.GetNames<AppointmentState>()) + ".");
            }
            stateFilter = parsed;
        }

        // gorme kurali servisten gelir (Admin hepsi, Veterinarian kendi, Member kendi hayvanlari)
        var appointments = await _appointmentService.GetViewableAsync(CurrentUserId(), CurrentRole());

        // REST API ile ayni: iki tarih de dahil (to gununun tamami)
        var fromStart = fromDate?.ToDateTime(TimeOnly.MinValue);
        var toEnd = toDate?.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // servis baslangica gore sirali getirir, sira korunur
        return appointments
            .Where(a => stateFilter == null || a.State == stateFilter)
            .Where(a => fromStart == null || a.StartTime >= fromStart)
            .Where(a => toEnd == null || a.StartTime < toEnd)
            .Select(AppointmentDto.From)
            .ToList();
    }

    // tarih metin olarak alinir ve burada cozulur: SDK'nin kendi donusturmesi hatada sadece genel bir mesaj verir
    // bos ise null, bicim yyyy-MM-dd degilse alan adiyla hata
    private static DateOnly? ParseOptionalDate(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (!DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new McpException($"'{value}' gecersiz tarih ({fieldName}). Bicim yyyy-MM-dd olmali, ornek: 2026-12-21.");
        }
        return date;
    }

    // token'dan gelen kullanici. /mcp giris istedigi icin her zaman doludur
    // sunucu durumsuz (stateless) calistigi icin her arac cagrisi kendi HTTP istegi icindedir
    private ClaimsPrincipal CurrentUser()
    {
        return _httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();
    }

    private string CurrentUserId()
    {
        return _userManager.GetUserId(CurrentUser()) ?? string.Empty;
    }

    // kullanicinin rolu, servisin erisim kurallari icin. rolu yoksa bos metin (hicbir kayda erisemez)
    // AppointmentsApiController'daki CurrentRole ile ayni
    private string CurrentRole()
    {
        var user = CurrentUser();
        if (user.IsInRole("Admin"))
        {
            return "Admin";
        }
        if (user.IsInRole("Veterinarian"))
        {
            return "Veterinarian";
        }
        if (user.IsInRole("Member"))
        {
            return "Member";
        }
        return string.Empty;
    }
}
