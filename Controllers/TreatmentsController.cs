// islemlerin (Treatment) listelenmesi, eklenmesi, duzenlenmesi ve silinmesi. sadece Admin
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class TreatmentsController : Controller
{
    private readonly ITreatmentService _treatmentService;

    public TreatmentsController(ITreatmentService treatmentService)
    {
        _treatmentService = treatmentService;
    }

    // GET: /Treatments
    public async Task<IActionResult> Index()
    {
        var treatments = await _treatmentService.GetAllAsync();
        return View(treatments);
    }

    // GET: /Treatments/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new TreatmentViewModel());
    }

    // POST: /Treatments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TreatmentViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var treatment = new Treatment
        {
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes!.Value, // Required oldugu icin burada bos olamaz
            Price = model.Price!.Value
        };

        await _treatmentService.AddAsync(treatment);
        TempData["Success"] = "Islem eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Treatments/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var treatment = await _treatmentService.GetByIdAsync(id);
        if (treatment == null)
        {
            return NotFound();
        }

        var model = new TreatmentViewModel
        {
            Id = treatment.Id,
            Name = treatment.Name,
            Description = treatment.Description,
            DurationMinutes = treatment.DurationMinutes,
            Price = treatment.Price
        };
        return View(model);
    }

    // POST: /Treatments/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TreatmentViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var treatment = new Treatment
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes!.Value,
            Price = model.Price!.Value
        };

        var updated = await _treatmentService.UpdateAsync(treatment);
        if (!updated)
        {
            return NotFound();
        }

        TempData["Success"] = "Islem guncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Treatments/Delete/5 -> onay sayfasi
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var treatment = await _treatmentService.GetByIdAsync(id);
        if (treatment == null)
        {
            return NotFound();
        }
        return View(treatment);
    }

    // POST: /Treatments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var treatment = await _treatmentService.GetByIdAsync(id);
        if (treatment == null)
        {
            return NotFound();
        }

        // randevusu olan islem silinmez, mesaj gosterilir
        if (await _treatmentService.HasAppointmentsAsync(id))
        {
            TempData["Error"] = "Bu isleme ait randevular oldugu icin silinemez.";
            return RedirectToAction(nameof(Index));
        }

        await _treatmentService.DeleteAsync(id);
        TempData["Success"] = "Islem silindi.";
        return RedirectToAction(nameof(Index));
    }
}
