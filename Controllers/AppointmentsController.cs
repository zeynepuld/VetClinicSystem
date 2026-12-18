// randevularin listelenmesi, olusturulmasi, detayi ve veteriner paneli (onay/red)
// gorme: Member sadece kendi hayvanlarinin randevularini, Veterinarian sadece kendi randevularini, Admin tumunu gorur
// olusturma, duzenleme, iptal: Admin ve Member. onay ve red: Admin veya randevunun veterineri
// tamamlama (muayene notu): sadece randevunun veterineri. silme: sadece Admin (muayene notu olan haric)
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

        var userId = CurrentUserId();

        List<Appointment> appointments;
        if (role == "Admin")
        {
            appointments = await _appointmentService.GetAllAsync();
        }
        else if (role == "Veterinarian")
        {
            appointments = await _appointmentService.GetByVetUserAsync(userId);
        }
        else if (role == "Member")
        {
            appointments = await _appointmentService.GetByOwnerAsync(userId);
        }
        else
        {
            appointments = new List<Appointment>();
        }

        // servis listeyi en yakin tarih once siralar. gecmis randevular en yeni once gosterilir
        var now = DateTime.Now;
        var upcoming = appointments.Where(a => a.StartTime >= now).ToList();
        var model = new AppointmentIndexViewModel
        {
            Past = appointments.Where(a => a.StartTime < now).OrderByDescending(a => a.StartTime).ToList()
        };

        // veteriner icin onay bekleyen gelecek randevular ayri bolumde, Yaklasan listesinde tekrar gosterilmez
        if (role == "Veterinarian")
        {
            model.PendingApproval = upcoming.Where(a => a.State == AppointmentState.Pending).ToList();
            model.Upcoming = upcoming.Where(a => a.State != AppointmentState.Pending).ToList();
        }
        else
        {
            model.Upcoming = upcoming;
        }

        // satirlardaki butonlar ve notlar icin kurallar servisten alinir:
        // ModifiableIds -> Duzenle ve Iptal Et gosterilir, TooLateIds -> Member'a "klinigi arayin" notu gosterilir
        ViewData["ModifiableIds"] = appointments
            .Where(a => _appointmentService.CanModify(a, role))
            .Select(a => a.Id)
            .ToHashSet();
        ViewData["TooLateIds"] = appointments
            .Where(a => _appointmentService.IsTooLateForMember(a, role))
            .Select(a => a.Id)
            .ToHashSet();
        // onay ve red (Admin ve randevunun veterineri): ApprovableIds -> Onayla, RejectableIds -> Reddet gosterilir
        ViewData["ApprovableIds"] = appointments
            .Where(a => _appointmentService.CanApprove(a, userId, role))
            .Select(a => a.Id)
            .ToHashSet();
        ViewData["RejectableIds"] = appointments
            .Where(a => _appointmentService.CanReject(a, userId, role))
            .Select(a => a.Id)
            .ToHashSet();
        // silme (sadece Admin, muayene notu olmayan randevular): DeletableIds -> Sil gosterilir
        ViewData["DeletableIds"] = appointments
            .Where(a => _appointmentService.CanDelete(a, role))
            .Select(a => a.Id)
            .ToHashSet();

        return View(model);
    }

    // GET: /Appointments/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var role = CurrentRole();
        var userId = CurrentUserId();
        var appointment = await _appointmentService.GetForViewAsync(id, userId, role);
        if (appointment == null)
        {
            return NotFound();
        }

        ViewData["CanModify"] = _appointmentService.CanModify(appointment, role);
        ViewData["TooLate"] = _appointmentService.IsTooLateForMember(appointment, role);
        ViewData["CanApprove"] = _appointmentService.CanApprove(appointment, userId, role);
        ViewData["CanReject"] = _appointmentService.CanReject(appointment, userId, role);
        ViewData["CanComplete"] = _appointmentService.CanComplete(appointment, userId, role);
        ViewData["CanDelete"] = _appointmentService.CanDelete(appointment, role);
        return View(appointment);
    }

    // GET: /Appointments/Complete/5 -> randevu ozeti ve muayene notu formu
    [HttpGet]
    [Authorize(Roles = "Veterinarian")]
    public async Task<IActionResult> Complete(int id)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        // baska veterinerin randevusu veya olmayan kayit: NotFound
        var appointment = await _appointmentService.GetForViewAsync(id, userId, role);
        if (appointment == null)
        {
            return NotFound();
        }

        // kural servisten gelir (sadece kendi randevusu, Approved ve gunu gelmis)
        if (!_appointmentService.CanComplete(appointment, userId, role))
        {
            TempData["Error"] = "Bu randevu tamamlanamaz. Sadece onaylanmis ve gunu gelmis randevular tamamlanabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new ExamNoteViewModel { AppointmentId = appointment.Id };
        FillSummary(model, appointment);
        return View(model);
    }

    // POST: /Appointments/Complete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Veterinarian")]
    public async Task<IActionResult> Complete(int id, ExamNoteViewModel model)
    {
        if (id != model.AppointmentId)
        {
            return NotFound();
        }

        var userId = CurrentUserId();
        var role = CurrentRole();

        var appointment = await _appointmentService.GetForViewAsync(id, userId, role);
        if (appointment == null)
        {
            return NotFound();
        }

        // form acikken durum degismis olabilir (ornegin randevu iptal edildi)
        if (!_appointmentService.CanComplete(appointment, userId, role))
        {
            TempData["Error"] = "Bu randevu tamamlanamaz. Sadece onaylanmis ve gunu gelmis randevular tamamlanabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (ModelState.IsValid)
        {
            // durum, muayene notu ve hayvanin kilosu servis icinde birlikte kaydedilir
            var error = await _appointmentService.CompleteAsync(id, userId, role,
                model.Diagnosis, model.TreatmentPlan, model.WeightKg);
            if (error == null)
            {
                TempData["Success"] = "Randevu tamamlandi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, error);
        }

        // ozet formdan degil kayittan yazilir
        FillSummary(model, appointment);
        return View(model);
    }

    // POST: /Appointments/Approve/5 (onay sayfasi yok, butondan dogrudan gelir)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veterinarian")]
    public async Task<IActionResult> Approve(int id)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        // veteriner icin baska veterinerin randevusu veya olmayan kayit: NotFound (Admin tum randevulari gorur)
        if (await _appointmentService.GetForViewAsync(id, userId, role) == null)
        {
            return NotFound();
        }

        // kurallar servis icinde kontrol edilir (Admin veya kendi randevusu, Pending ve baslangici gelecekte)
        var error = await _appointmentService.ApproveAsync(id, userId, role);
        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] = "Randevu onaylandi.";
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: /Appointments/Reject/5 (onay sayfasi yok, tarayicinin confirm penceresiyle sorulur)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veterinarian")]
    public async Task<IActionResult> Reject(int id)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        if (await _appointmentService.GetForViewAsync(id, userId, role) == null)
        {
            return NotFound();
        }

        // kurallar servis icinde kontrol edilir (Admin veya kendi randevusu, Pending)
        var error = await _appointmentService.RejectAsync(id, userId, role);
        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] = "Randevu reddedildi.";
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: /Appointments/Create?treatmentId=1&vetId=2&date=2026-12-21
    // parametreler istege bagli: ana sayfadaki "Hemen randevu al" formundan gelen secimler formu doldurur.
    // giris yapilmamissa [Authorize] Login sayfasina bu adresle (ReturnUrl) yonlendirir, giristen sonra buraya donulur
    // secimler burada kontrol edilmez; kurallar form gonderilince serviste (CreateAsync) kontrol edilir
    [HttpGet]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Create(int? treatmentId, int? vetId, DateOnly? date)
    {
        var model = new AppointmentFormViewModel
        {
            TreatmentId = treatmentId,
            VetId = vetId,
            Date = date
        };
        await FillFormAsync(model, includePets: true);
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
        await FillFormAsync(model, includePets: true);
        return View(model);
    }

    // GET: /Appointments/Edit/5
    [HttpGet]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Edit(int id)
    {
        var role = CurrentRole();

        // baskasinin randevusu veya olmayan kayit: NotFound
        var appointment = await _appointmentService.GetForManageAsync(id, CurrentUserId(), role);
        if (appointment == null)
        {
            return NotFound();
        }

        // durum ve 24 saat kurali servisten gelir. izin yoksa mesajla detay sayfasina donulur
        var blockReason = _appointmentService.GetEditBlockReason(appointment, role);
        if (blockReason != null)
        {
            TempData["Error"] = blockReason;
            return RedirectToAction(nameof(Details), new { id });
        }

        // form mevcut degerlerle dolu gelir
        var model = new AppointmentFormViewModel
        {
            Id = appointment.Id,
            TreatmentId = appointment.TreatmentId,
            VetId = appointment.VetId,
            Date = DateOnly.FromDateTime(appointment.StartTime),
            Time = TimeOnly.FromDateTime(appointment.StartTime)
        };
        FillEditInfo(model, appointment);
        await FillFormAsync(model, includePets: false);
        return View(model);
    }

    // POST: /Appointments/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var userId = CurrentUserId();
        var role = CurrentRole();

        var appointment = await _appointmentService.GetForManageAsync(id, userId, role);
        if (appointment == null)
        {
            return NotFound();
        }

        // form acikken durum degismis veya 24 saat siniri gecilmis olabilir
        var blockReason = _appointmentService.GetEditBlockReason(appointment, role);
        if (blockReason != null)
        {
            TempData["Error"] = blockReason;
            return RedirectToAction(nameof(Details), new { id });
        }

        // hayvan duzenleme formunda yok ve degistirilemez, Required kontrolu disinda tutulur
        ModelState.Remove(nameof(model.PetId));

        if (ModelState.IsValid)
        {
            // mesaj secimi icin: kaydetmeden once bir sey degisti mi?
            var newStart = model.Date!.Value.ToDateTime(model.Time!.Value);
            var changed = appointment.TreatmentId != model.TreatmentId
                || appointment.VetId != model.VetId
                || appointment.StartTime != newStart;

            // yetki, durum, 24 saat ve kural 2-8 servis icinde tekrar kontrol edilir
            var error = await _appointmentService.UpdateAsync(id, model.TreatmentId!.Value, model.VetId!.Value,
                model.Date.Value, model.Time.Value, userId, role);
            if (error == null)
            {
                TempData["Success"] = changed
                    ? "Randevu guncellendi. Veteriner onayi bekleniyor."
                    : "Degisiklik yapilmadi.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(error.MemberNames.FirstOrDefault() ?? string.Empty, error.ErrorMessage ?? string.Empty);
        }

        // hata varsa hayvan adi ve en gec tarih formdan degil kayittan yazilir
        FillEditInfo(model, appointment);
        await FillFormAsync(model, includePets: false);
        return View(model);
    }

    // GET: /Appointments/Cancel/5 -> onay sayfasi
    [HttpGet]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Cancel(int id)
    {
        var role = CurrentRole();

        // baskasinin randevusu veya olmayan kayit: NotFound
        var appointment = await _appointmentService.GetForManageAsync(id, CurrentUserId(), role);
        if (appointment == null)
        {
            return NotFound();
        }

        // durum ve 24 saat kurali servisten gelir. izin yoksa mesajla detay sayfasina donulur
        var blockReason = _appointmentService.GetCancelBlockReason(appointment, role);
        if (blockReason != null)
        {
            TempData["Error"] = blockReason;
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(appointment);
    }

    // POST: /Appointments/Cancel/5
    [HttpPost, ActionName("Cancel")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> CancelConfirmed(int id)
    {
        var userId = CurrentUserId();
        var role = CurrentRole();

        if (await _appointmentService.GetForManageAsync(id, userId, role) == null)
        {
            return NotFound();
        }

        // yetki, durum ve 24 saat servis icinde tekrar kontrol edilir (onay sayfasi acikken sure dolmus olabilir)
        var error = await _appointmentService.CancelAsync(id, userId, role);
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Appointments/Delete/5 -> onay sayfasi (randevu ozeti)
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var role = CurrentRole();

        // Admin tum randevulari gorur: null ise kayit yok
        var appointment = await _appointmentService.GetForViewAsync(id, CurrentUserId(), role);
        if (appointment == null)
        {
            return NotFound();
        }

        // kural servisten gelir (muayene notu olan randevu silinemez). izin yoksa mesajla detay sayfasina donulur
        var blockReason = _appointmentService.GetDeleteBlockReason(appointment, role);
        if (blockReason != null)
        {
            TempData["Error"] = blockReason;
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(appointment);
    }

    // POST: /Appointments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var role = CurrentRole();

        if (await _appointmentService.GetForViewAsync(id, CurrentUserId(), role) == null)
        {
            return NotFound();
        }

        // kural servis icinde tekrar kontrol edilir (onay sayfasi acikken randevu tamamlanmis olabilir)
        var error = await _appointmentService.DeleteAsync(id, role);
        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // tamamlama formunun ustundeki randevu ozeti
    private static void FillSummary(ExamNoteViewModel model, Appointment appointment)
    {
        model.PetName = appointment.Pet.Name;
        model.OwnerName = $"{appointment.Pet.Owner.FullName} ({appointment.Pet.Owner.Email})";
        model.TreatmentName = appointment.Treatment.Name;
        model.StartTime = appointment.StartTime;
    }

    // duzenleme formunun ustundeki bilgiler: hayvan (degistirilemez) ve yeni tarihin en gec olabilecegi gun
    private void FillEditInfo(AppointmentFormViewModel model, Appointment appointment)
    {
        model.PetName = CurrentRole() == "Member"
            ? appointment.Pet.Name
            : $"{appointment.Pet.Name} - {appointment.Pet.Owner.FullName} ({appointment.Pet.Owner.Email})";
        model.MaxDate = DateOnly.FromDateTime(appointment.StartTime).AddDays(7);
    }

    // formun acilir listelerini ve alttaki bilgi tablolarini doldurur
    // includePets: duzenlemede hayvan secilmez, liste doldurulmaz
    private async Task FillFormAsync(AppointmentFormViewModel model, bool includePets)
    {
        // hayvanlar: Member sadece kendi hayvanlarini, Admin tum hayvanlari sahibiyle gorur
        if (includePets && CurrentRole() == "Admin")
        {
            var pets = await _petService.GetAllAsync();
            model.PetOptions = pets
                .Select(p => new SelectListItem($"{p.Name} - {p.Owner.FullName} ({p.Owner.Email})", p.Id.ToString()))
                .ToList();
        }
        else if (includePets)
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
