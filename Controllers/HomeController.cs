// controller gelen istegi karsilar ne yapilacagina karar verir.
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

public class HomeController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly ITreatmentService _treatmentService;
    private readonly IVetService _vetService;

    public HomeController(IClinicService clinicService, ITreatmentService treatmentService, IVetService vetService)
    {
        _clinicService = clinicService;
        _treatmentService = treatmentService;
        _vetService = vetService;
    }

    // GET: / -> ana sayfa. herkes gorebilir (giris gerekmez)
    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var clinic = await _clinicService.GetAsync();

        var model = new HomeViewModel
        {
            Address = clinic?.Address,
            Phone = clinic?.Phone,
            Today = now.DayOfWeek,
            // acik/kapali kurali serviste: bugunun satiri, kapali isareti ve saat araligi
            IsOpenNow = clinic != null && _clinicService.IsOpenAt(clinic, now),
            WorkingHours = clinic == null
                ? new List<WorkingHour>()
                : clinic.WorkingHours.OrderBy(w => DayNames.Order(w.DayOfWeek)).ToList(),
            Treatments = await _treatmentService.GetAllAsync(),
            Vets = await _vetService.GetAllAsync(),
            MinDate = DateOnly.FromDateTime(now)
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
