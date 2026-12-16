// REST API: randevular (giris gerekli)
//   GET  api/appointments              -> gorebildigi randevular, baslangica gore sirali. istege bagli ?state= ?from= ?to=
//   GET  api/appointments/{id}         -> tek randevu, yoksa veya gorme yetkisi yoksa 404
//   POST api/appointments              -> yeni randevu (Admin, Member). 201 + Location, kural hatasinda 400
//   POST api/appointments/{id}/cancel  -> iptal (Admin, Member). 200, 400 veya 404
// giris yoksa 401, rol yetmiyorsa 403 (Program.cs'teki cookie ayari /api icin yonlendirme yapmaz)
// tum kurallar IAppointmentService icindedir, controller sadece servisi cagirir ve DTO dondurur
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly UserManager<AppUser> _userManager;

    public AppointmentsApiController(IAppointmentService appointmentService, UserManager<AppUser> userManager)
    {
        _appointmentService = appointmentService;
        _userManager = userManager;
    }

    // GET: api/appointments?state=Pending&from=2026-12-01&to=2026-12-31
    // state: Pending, Approved, Rejected, Completed, Cancelled (gecersiz deger -> 400)
    // from ve to: yyyy-MM-dd, iki uc da dahil (to gununun tamami)
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll(
        [FromQuery] AppointmentState? state, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        // gorme kurali servisten gelir (Admin hepsi, Veterinarian kendi, Member kendi hayvanlari)
        var appointments = await _appointmentService.GetViewableAsync(CurrentUserId(), CurrentRole());

        var fromStart = from?.ToDateTime(TimeOnly.MinValue);
        var toEnd = to?.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // servis baslangica gore sirali getirir, sira korunur
        var result = appointments
            .Where(a => state == null || a.State == state)
            .Where(a => fromStart == null || a.StartTime >= fromStart)
            .Where(a => toEnd == null || a.StartTime < toEnd)
            .Select(AppointmentDto.From)
            .ToList();

        return Ok(result);
    }

    // GET: api/appointments/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        // kayit yoksa veya gorme yetkisi yoksa null (iki durum ayirt edilmez -> 404)
        var appointment = await _appointmentService.GetForViewAsync(id, CurrentUserId(), CurrentRole());
        if (appointment == null)
        {
            return NotFound();
        }

        return Ok(AppointmentDto.From(appointment));
    }

    // POST: api/appointments
    // govde: { "petId": 1, "treatmentId": 2, "vetId": 1, "date": "2026-12-21", "time": "10:30" }
    // eksik alan -> 400 (ApiController otomatik, bu metoda gelinmez)
    [HttpPost]
    [Authorize(Roles = "Admin,Member")]
    public async Task<ActionResult<AppointmentDto>> Create(AppointmentCreateDto dto)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        // kural 1: Member baskasinin hayvanini gonderirse (veya hayvan yoksa) 404, web formundaki gibi
        if (await _appointmentService.GetBookablePetAsync(dto.PetId!.Value, userId, role) == null)
        {
            return NotFound();
        }

        // kural 1-7 servis icinde kontrol edilir. hata varsa ilgili alanin adi ve mesajiyla doner
        var (error, id) = await _appointmentService.CreateWithIdAsync(dto.PetId.Value, dto.TreatmentId!.Value,
            dto.VetId!.Value, dto.Date!.Value, dto.Time!.Value, userId, role);
        if (error != null)
        {
            ModelState.AddModelError(error.MemberNames.FirstOrDefault() ?? string.Empty, error.ErrorMessage ?? string.Empty);
            return ValidationProblem(ModelState);
        }

        // olusan kayit gorme kuraliyla tekrar okunur (islem ve veteriner adlari icin)
        var created = await _appointmentService.GetForViewAsync(id, userId, role);
        if (created == null)
        {
            return NotFound();
        }

        // 201 + Location: /api/appointments/{id}
        return CreatedAtAction(nameof(GetById), new { id }, AppointmentDto.From(created));
    }

    // POST: api/appointments/5/cancel
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Admin,Member")]
    public async Task<ActionResult<AppointmentDto>> Cancel(int id)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        // baskasinin randevusu veya olmayan kayit: 404
        if (await _appointmentService.GetForManageAsync(id, userId, role) == null)
        {
            return NotFound();
        }

        // durum ve 24 saat kurali servis icinde kontrol edilir. engel varsa genel hata olarak 400
        var error = await _appointmentService.CancelAsync(id, userId, role);
        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            return ValidationProblem(ModelState);
        }

        var cancelled = await _appointmentService.GetForViewAsync(id, userId, role);
        if (cancelled == null)
        {
            return NotFound();
        }

        return Ok(AppointmentDto.From(cancelled));
    }

    // giris yapmis kullanicinin Id'si ([Authorize] oldugu icin bos olmaz)
    private string CurrentUserId()
    {
        return _userManager.GetUserId(User) ?? string.Empty;
    }

    // kullanicinin rolu, servisin erisim kurallari icin. rolu yoksa bos metin (hicbir kayda erisemez)
    private string CurrentRole()
    {
        if (User.IsInRole("Admin"))
        {
            return "Admin";
        }
        if (User.IsInRole("Veterinarian"))
        {
            return "Veterinarian";
        }
        if (User.IsInRole("Member"))
        {
            return "Member";
        }
        return string.Empty;
    }
}
