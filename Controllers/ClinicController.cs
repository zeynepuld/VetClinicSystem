// klinik ayarlari: ad, adres, telefon ve haftalik calisma saatleri tek formda. sadece Admin
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class ClinicController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    // GET: /Clinic/Edit
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var clinic = await _clinicService.GetAsync();
        if (clinic == null)
        {
            return NotFound();
        }

        var model = new ClinicSettingsViewModel
        {
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone
        };

        // satirlar pazartesiden pazara; kayitli olmayan gun olursa varsayilan saatlerle gelir
        foreach (var day in DayNames.Week)
        {
            var hour = clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == day);
            model.WorkingHours.Add(new WorkingHourViewModel
            {
                DayOfWeek = day,
                OpenTime = hour?.OpenTime ?? new TimeOnly(9, 0),
                CloseTime = hour?.CloseTime ?? new TimeOnly(18, 0),
                IsClosed = hour?.IsClosed ?? false
            });
        }

        return View(model);
    }

    // POST: /Clinic/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicSettingsViewModel model)
    {
        // formdan 7 gunun her biri tam bir kez gelmeli
        var days = model.WorkingHours.Select(h => h.DayOfWeek).ToList();
        if (days.Count != 7 || days.Distinct().Count() != 7)
        {
            ModelState.AddModelError(string.Empty, "Calisma saatleri eksik veya hatali gonderildi.");
        }

        // acik gunlerde kapanis acilistan sonra olmali
        for (int i = 0; i < model.WorkingHours.Count; i++)
        {
            var hour = model.WorkingHours[i];
            if (!hour.IsClosed && hour.OpenTime != null && hour.CloseTime != null
                && hour.CloseTime <= hour.OpenTime)
            {
                ModelState.AddModelError($"WorkingHours[{i}].CloseTime",
                    "Kapanis saati acilis saatinden sonra olmalidir.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var workingHours = model.WorkingHours.Select(h => new WorkingHour
        {
            DayOfWeek = h.DayOfWeek,
            OpenTime = h.OpenTime!.Value, // Required oldugu icin burada bos olamaz
            CloseTime = h.CloseTime!.Value,
            IsClosed = h.IsClosed
        }).ToList();

        var updated = await _clinicService.UpdateAsync(model.Name, model.Address, model.Phone, workingHours);
        if (!updated)
        {
            return NotFound();
        }

        TempData["Success"] = "Klinik ayarlari kaydedildi.";
        return RedirectToAction(nameof(Edit));
    }
}
