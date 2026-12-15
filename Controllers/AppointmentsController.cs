// randevularin listelenmesi, olusturulmasi ve detayi
// gorme: Member sadece kendi hayvanlarinin randevularini, Admin ve Veterinarian tum randevulari gorur
// olusturma: Admin ve Member. Veterinarian randevu olusturamaz
// tum randevu kurallari IAppointmentService icindedir, controller sadece servisi cagirir
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly ITreatmentService _treatmentService;
    private readonly IClinicService _clinicService;
    private readonly UserManager<AppUser> _userManager;

    public AppointmentsController(IAppointmentService appointmentService, IPetService petService,
        ITreatmentService treatmentService, IClinicService clinicService, UserManager<AppUser> userManager)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _treatmentService = treatmentService;
        _clinicService = clinicService;
        _userManager = userManager;
    }

    // GET: /Appointments
    public async Task<IActionResult> Index()
    {
        var role = CurrentRole();

        List<Appointment> appointments;
        if (role == "Admin" || role == "Veterinarian")
        {
            appointments = await _appointmentService.GetAllAsync();
        }
        else if (role == "Member")
        {
            appointments = await _appointmentService.GetByOwnerAsync(CurrentUserId());
        }
        else
        {
            appointments = new List<Appointment>();
        }

        // servis listeyi en yakin tarih once siralar. gecmis randevular en yeni once gosterilir
        var now = DateTime.Now;
        var model = new AppointmentIndexViewModel
        {
            Upcoming = appointments.Where(a => a.StartTime >= now).ToList(),
            Past = appointments.Where(a => a.StartTime < now).OrderByDescending(a => a.StartTime).ToList()
        };
        return View(model);
    }

    // GET: /Appointments/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetForViewAsync(id, CurrentUserId(), CurrentRole());
        if (appointment == null)
        {
            return NotFound();
        }
        return View(appointment);
    }

    // GET: /Appointments/Create
    [HttpGet]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Create()
    {
        var model = new AppointmentFormViewModel();
        await FillFormAsync(model);
        return View(model);
    }

    // POST: /Appointments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        // kural 1: Member baskasinin hayvanini secerse (formu degistirerek) NotFound
        if (model.PetId.HasValue &&
            await _appointmentService.GetBookablePetAsync(model.PetId.Value, userId, role) == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            // kural 1-7 servis icinde kontrol edilir. hata varsa ilgili alanin adiyla doner
            var error = await _appointmentService.CreateAsync(model.PetId!.Value, model.TreatmentId!.Value,
                model.VetId!.Value, model.Date!.Value, model.Time!.Value, userId, role);
            if (error == null)
            {
                TempData["Success"] = "Randevu talebiniz alindi. Veteriner onayi bekleniyor.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(error.MemberNames.FirstOrDefault() ?? string.Empty, error.ErrorMessage ?? string.Empty);
        }

        // hata varsa secenekler ve bilgi tablolari tekrar doldurulur
        await FillFormAsync(model);
        return View(model);
    }

    // formun acilir listelerini ve alttaki bilgi tablolarini doldurur
    private async Task FillFormAsync(AppointmentFormViewModel model)
    {
        // hayvanlar: Member sadece kendi hayvanlarini, Admin tum hayvanlari sahibiyle gorur
        if (CurrentRole() == "Admin")
        {
            var pets = await _petService.GetAllAsync();
            model.PetOptions = pets
                .Select(p => new SelectListItem($"{p.Name} - {p.Owner.FullName} ({p.Owner.Email})", p.Id.ToString()))
                .ToList();
        }
        else
        {
            var pets = await _petService.GetByOwnerAsync(CurrentUserId());
            model.PetOptions = pets
                .Select(p => new SelectListItem(p.Name, p.Id.ToString()))
                .ToList();
        }

        var treatments = await _treatmentService.GetAllAsync();
        model.TreatmentOptions = treatments
            .Select(t => new SelectListItem($"{t.Name} ({t.DurationMinutes} dk, {t.Price.ToString("N2")} TL)", t.Id.ToString()))
            .ToList();

        // veterinerler hem secim kutusunda hem bilgi tablosunda kullanilir
        model.Vets = await _appointmentService.GetVetsWithScheduleAsync();
        model.VetOptions = model.Vets
            .Select(v => new SelectListItem(v.FullName, v.Id.ToString()))
            .ToList();

        // saatler: 08:00 - 20:00 arasi 15 dakikada bir
        model.TimeOptions = new List<SelectListItem>();
        for (var time = new TimeOnly(8, 0); time <= new TimeOnly(20, 0); time = time.AddMinutes(15))
        {
            var text = time.ToString("HH:mm");
            model.TimeOptions.Add(new SelectListItem(text, text));
        }

        // klinik calisma saatleri, pazartesiden pazara
        var clinic = await _clinicService.GetAsync();
        model.WorkingHours = clinic == null
            ? new List<WorkingHour>()
            : clinic.WorkingHours.OrderBy(w => DayNames.Order(w.DayOfWeek)).ToList();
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
