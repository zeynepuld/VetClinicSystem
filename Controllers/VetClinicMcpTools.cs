// MCP sunucusunun araclari (tool). adres: /mcp, giris zorunlu (Authorization: Bearer <token>, token: POST api/auth/token)
// araclar giris yapmis kullanici adina calisir. kullanici ve rolu token'dan gelir, istemci gonderemez
//   whoami                -> giris yapan kullanici ve rolu
//   list_treatments       -> tum islemler (her rol). istege bagli maxPrice
//   list_vets             -> veterinerler ve yaptiklari islemler (her rol). istege bagli treatmentId
//   list_my_pets          -> Admin ve Veterinarian tum hayvanlar, Member sadece kendi hayvanlari (sitedeki kural)
//   get_pet_vaccinations  -> hayvanin asilari ada gore (yapilan ve yaklasan). gorme kurali list_my_pets ve
//                            Hayvan Detay sayfasiyla ayni (IPetService.GetForViewAsync)
//   list_my_appointments  -> Admin hepsi, Veterinarian kendi randevulari, Member kendi hayvanlarinin randevulari
//   create_appointment    -> yeni randevu (veri yazar). sadece Admin ve Member
//   cancel_appointment    -> randevu iptali (veri yazar, 24 saat kurali servisten). sadece Admin ve Member
// [Authorize(Roles = ...)] olan araclar, rolu yetmeyen kullaniciya listede gosterilmez ve cagrilirsa yetki hatasi doner
// (Program.cs'teki AddAuthorizationFilters sayesinde)
// tum kurallar servislerdedir, araclar sadece servisi cagirir ve DTO dondurur (REST API controller'lari gibi)
// hata durumunda McpException atilir: mesaji istemciye hata sonucu (isError) olarak gider
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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
        var pets = await VisiblePetsAsync();
        return pets.Select(PetDto.From).ToList();
    }

    [McpServerTool(Name = "get_pet_vaccinations", ReadOnly = true)]
    [Description("Bir evcil hayvanin asilarini hayvanin adiyla getirir: yapilan asilar (asi adi, yapildigi tarih, " +
                 "sonraki doz tarihi; en yeni once) ve yaklasan dozlar (bugun ve sonrasi; en yakin once). " +
                 "Member sadece kendi hayvanlarini, Admin ve Veterinarian tum hayvanlari gorur. " +
                 "Ayni adda birden fazla hayvan varsa her biri sahibinin adiyla ayri doner. " +
                 "Hic asi veya yaklasan doz yoksa Message alaninda bunu soyleyen bir cumle vardir.")]
    public async Task<List<object>> GetPetVaccinations(
        [Description("Hayvanin adi (list_my_pets). Buyuk/kucuk harf fark etmez, ornek: Pamuk")] string petName)
    {
        if (string.IsNullOrWhiteSpace(petName))
        {
            throw new McpException("Hayvan adi (petName) zorunludur.");
        }

        var userId = CurrentUserId();
        var role = CurrentRole();

        // 1) kullanicinin gorebildigi hayvanlar icinde adi eslesenler (list_my_pets ile ayni kural)
        var matches = (await VisiblePetsAsync())
            .Where(p => string.Equals(p.Name.Trim(), petName.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();

        // yok veya baskasinin hayvani: ayni mesaj (baskasinin hayvaninin var olup olmadigi belli olmasin)
        if (matches.Count == 0)
        {
            throw new McpException($"'{petName.Trim()}' adinda gorebileceginiz bir hayvan bulunamadi.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var result = new List<object>();

        foreach (var match in matches)
        {
            // 2) asilar Hayvan Detay sayfasiyla ayni yoldan gelir. GetForViewAsync gorme kuralini tekrar uygular
            //    ve asilari en yeniden eskiye sirali getirir
            var pet = await _petService.GetForViewAsync(match.Id, userId, role);
            if (pet == null)
            {
                continue;
            }

            // sonraki dozu bugun veya sonra olanlar, en yakin once
            var upcoming = pet.Vaccinations
                .Where(v => v.NextDueDate >= today)
                .OrderBy(v => v.NextDueDate)
                .Select(v => new { v.VaccineName, v.NextDueDate })
                .ToList();

            // bos listeler yerine acik bir cumle: model "bulunamadi" ile "asi yok"u karistirmasin
            string? message = null;
            if (pet.Vaccinations.Count == 0)
            {
                message = $"{pet.Name} icin kayitli asi bulunmuyor.";
            }
            else if (upcoming.Count == 0)
            {
                message = $"{pet.Name} icin yaklasan asi dozu bulunmuyor.";
            }

            result.Add(new
            {
                PetName = pet.Name,
                OwnerName = pet.Owner.FullName,
                Message = message,
                // yapilan asilar
                PastVaccinations = pet.Vaccinations
                    .Select(v => new { v.VaccineName, v.AdministeredDate, v.NextDueDate })
                    .ToList(),
                UpcomingDoses = upcoming
            });
        }

        if (result.Count == 0)
        {
            throw new McpException($"'{petName.Trim()}' adinda gorebileceginiz bir hayvan bulunamadi.");
        }
        return result;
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

    // veri yazan arac. Veterinarian ve rolsuz kullanici yetki hatasi alir (REST API'deki 403 gibi) ve araci listede gormez
    [McpServerTool(Name = "create_appointment", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Authorize(Roles = "Admin,Member")]
    [Description("Yeni randevu olusturur, durum Pending (onay bekliyor) olur. Member sadece kendi hayvanina, " +
                 "Admin herhangi bir hayvana randevu alabilir. Veteriner bu islemi yapan ve o saatte musait olmali, " +
                 "saat kliniginin calisma saatleri icinde ve baska randevuyla cakismamali. Sure ve ucret islemden alinir.")]
    public async Task<AppointmentDto> CreateAppointment(
        [Description("Hayvanin Id'si (list_my_pets)")] int petId,
        [Description("Islemin Id'si (list_treatments)")] int treatmentId,
        [Description("Veterinerin Id'si (list_vets)")] int vetId,
        [Description("Randevu tarihi, yyyy-MM-dd (ornek: 2026-12-21)")] string date,
        [Description("Baslangic saati, HH:mm (ornek: 10:30)")] string time)
    {
        var parsedDate = ParseOptionalDate(date, "date")
            ?? throw new McpException("Tarih zorunludur (date). Bicim yyyy-MM-dd olmali, ornek: 2026-12-21.");
        var parsedTime = ParseTime(time, "time");

        var userId = CurrentUserId();
        var role = CurrentRole();

        // kural 1-7 servis icinde kontrol edilir (hayvanin sahibi dahil). hata varsa ilgili alanin adiyla doner
        var (error, id) = await _appointmentService.CreateWithIdAsync(
            petId, treatmentId, vetId, parsedDate, parsedTime, userId, role);
        if (error != null)
        {
            throw new McpException(WithField(error));
        }

        // olusan kayit gorme kuraliyla tekrar okunur (islem ve veteriner adlari icin)
        var created = await _appointmentService.GetForViewAsync(id, userId, role)
            ?? throw new McpException("Randevu bulunamadi.");

        return AppointmentDto.From(created);
    }

    // veri yazan arac. kayit silinmez, durumu Cancelled olur. Veterinarian yetki hatasi alir
    [McpServerTool(Name = "cancel_appointment", ReadOnly = false, Destructive = true, Idempotent = false)]
    [Authorize(Roles = "Admin,Member")]
    [Description("Randevuyu iptal eder (durum Cancelled olur, kayit silinmez). Sadece Pending veya Approved randevu " +
                 "iptal edilebilir. Member sadece kendi hayvaninin randevusunu ve baslangica 24 saatten fazla " +
                 "varken iptal edebilir, Admin icin 24 saat siniri yoktur.")]
    public async Task<AppointmentDto> CancelAppointment(
        [Description("Randevunun Id'si (list_my_appointments)")] int appointmentId)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        // yetki (baskasinin randevusu -> bulunamadi), durum ve 24 saat kurali servis icinde kontrol edilir
        var error = await _appointmentService.CancelAsync(appointmentId, userId, role);
        if (error != null)
        {
            throw new McpException(error);
        }

        var cancelled = await _appointmentService.GetForViewAsync(appointmentId, userId, role)
            ?? throw new McpException("Randevu bulunamadi.");

        return AppointmentDto.From(cancelled);
    }

    // kullanicinin gorebildigi hayvanlar, ada gore sirali (list_my_pets ve get_pet_vaccinations kullanir)
    // gorme kurali IPetService ile ayni: Admin ve Veterinarian hepsi, Member kendi hayvanlari, rolsuz hicbiri
    private async Task<List<Pet>> VisiblePetsAsync()
    {
        return CurrentRole() switch
        {
            "Admin" or "Veterinarian" => await _petService.GetAllAsync(),
            "Member" => await _petService.GetByOwnerAsync(CurrentUserId()),
            _ => new List<Pet>()
        };
    }

    // servisin dondurdugu hata: mesajin sonuna aracin parametre adi eklenir (PetId -> petId), alan yoksa sadece mesaj
    private static string WithField(ValidationResult error)
    {
        var message = error.ErrorMessage ?? "Randevu olusturulamadi.";
        var field = error.MemberNames.FirstOrDefault();
        if (string.IsNullOrEmpty(field))
        {
            return message;
        }
        return $"{message} ({char.ToLowerInvariant(field[0])}{field[1..]})";
    }

    // saat metin olarak alinir: HH:mm (10:30) veya H:mm (9:30)
    private static TimeOnly ParseTime(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value)
            || !TimeOnly.TryParseExact(value.Trim(), new[] { "HH:mm", "H:mm" }, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var time))
        {
            throw new McpException($"'{value}' gecersiz saat ({fieldName}). Bicim HH:mm olmali, ornek: 10:30.");
        }
        return time;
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
