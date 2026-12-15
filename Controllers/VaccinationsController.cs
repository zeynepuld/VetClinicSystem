// asi kayitlarinin eklenmesi, duzenlenmesi ve silinmesi. sadece Admin ve Veterinarian
// islemler hayvanin detay sayfasindan baslar ve bitince oraya geri doner
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin,Veterinarian")]
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinationService;

    public VaccinationsController(IVaccinationService vaccinationService)
    {
        _vaccinationService = vaccinationService;
    }

    // GET: /Vaccinations/Create?petId=5
    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var petName = await _vaccinationService.GetPetNameAsync(petId);
        if (petName == null)
        {
            return NotFound();
        }

        return View(new VaccinationViewModel { PetId = petId, PetName = petName });
    }

    // POST: /Vaccinations/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationViewModel model)
    {
        // gizli alandan gelen hayvan gercekten var mi?
        var petName = await _vaccinationService.GetPetNameAsync(model.PetId);
        if (petName == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.PetName = petName;
            return View(model);
        }

        var vaccination = new Vaccination
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate!.Value, // Required oldugu icin burada bos olamaz
            NextDueDate = model.NextDueDate
        };

        await _vaccinationService.AddAsync(vaccination);
        TempData["Success"] = "Asi kaydi eklendi.";
        return RedirectToAction("Details", "Pets", new { id = model.PetId });
    }

    // GET: /Vaccinations/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        if (vaccination == null)
        {
            return NotFound();
        }

        var model = new VaccinationViewModel
        {
            Id = vaccination.Id,
            PetId = vaccination.PetId,
            PetName = vaccination.Pet.Name,
            VaccineName = vaccination.VaccineName,
            AdministeredDate = vaccination.AdministeredDate,
            NextDueDate = vaccination.NextDueDate
        };
        return View(model);
    }

    // POST: /Vaccinations/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        // hayvan bilgisi formdan degil, veritabanindaki kayittan alinir
        var existing = await _vaccinationService.GetByIdAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.PetId = existing.PetId;
            model.PetName = existing.Pet.Name;
            return View(model);
        }

        var vaccination = new Vaccination
        {
            Id = model.Id,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate!.Value,
            NextDueDate = model.NextDueDate
        };

        var updated = await _vaccinationService.UpdateAsync(vaccination);
        if (!updated)
        {
            return NotFound();
        }

        TempData["Success"] = "Asi kaydi guncellendi.";
        return RedirectToAction("Details", "Pets", new { id = existing.PetId });
    }

    // GET: /Vaccinations/Delete/5 -> onay sayfasi
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        if (vaccination == null)
        {
            return NotFound();
        }
        return View(vaccination);
    }

    // POST: /Vaccinations/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        if (vaccination == null)
        {
            return NotFound();
        }

        var petId = vaccination.PetId;
        await _vaccinationService.DeleteAsync(id);

        TempData["Success"] = "Asi kaydi silindi.";
        return RedirectToAction("Details", "Pets", new { id = petId });
    }
}
