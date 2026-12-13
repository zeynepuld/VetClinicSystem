// veterinerlerin listelenmesi, eklenmesi, duzenlenmesi ve silinmesi. sadece Admin
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class VetsController : Controller
{
    private readonly IVetService _vetService;
    private readonly ITreatmentService _treatmentService;

    public VetsController(IVetService vetService, ITreatmentService treatmentService)
    {
        _vetService = vetService;
        _treatmentService = treatmentService;
    }

    // GET: /Vets
    public async Task<IActionResult> Index()
    {
        var vets = await _vetService.GetAllAsync();
        return View(vets);
    }

    // GET: /Vets/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new VetCreateViewModel());
    }

    // POST: /Vets/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VetCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _vetService.CreateAsync(model.FullName, model.Title, model.Email, model.Password);
        if (result.Succeeded)
        {
            TempData["Success"] = "Veteriner ve giris hesabi olusturuldu.";
            return RedirectToAction(nameof(Index));
        }

        // Identity'nin hatalarini (ornegin "bu e-posta kullaniliyor") forma ekle
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
        return View(model);
    }

    // GET: /Vets/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet == null)
        {
            return NotFound();
        }

        var model = new VetEditViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Title = vet.Title,
            Email = vet.User?.Email,
            SelectedProfessionIds = vet.Professions.Select(p => p.Id).ToList(),
            SelectedTreatmentIds = vet.Treatments.Select(t => t.Id).ToList()
        };
        await FillOptionsAsync(model);
        return View(model);
    }

    // POST: /Vets/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VetEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            // hata varsa secim kutularinin secenekleri tekrar doldurulur
            await FillOptionsAsync(model);
            return View(model);
        }

        var updated = await _vetService.UpdateAsync(model.Id, model.FullName, model.Title,
            model.SelectedProfessionIds, model.SelectedTreatmentIds);
        if (!updated)
        {
            return NotFound();
        }

        TempData["Success"] = "Veteriner guncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Vets/Delete/5 -> onay sayfasi
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet == null)
        {
            return NotFound();
        }
        return View(vet);
    }

    // POST: /Vets/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet == null)
        {
            return NotFound();
        }

        // randevusu olan veteriner silinmez, mesaj gosterilir
        if (await _vetService.HasAppointmentsAsync(id))
        {
            TempData["Error"] = "Bu veterinere ait randevular oldugu icin silinemez.";
            return RedirectToAction(nameof(Index));
        }

        // hesabina kayitli evcil hayvan varsa hesap silinemez
        if (await _vetService.HasOwnedPetsAsync(id))
        {
            TempData["Error"] = "Bu veterinerin hesabina kayitli evcil hayvanlar oldugu icin silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var deleted = await _vetService.DeleteAsync(id);
        if (!deleted)
        {
            TempData["Error"] = "Veteriner silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Veteriner ve giris hesabi silindi.";
        return RedirectToAction(nameof(Index));
    }

    // edit formundaki coklu secim kutularinin seceneklerini doldurur
    private async Task FillOptionsAsync(VetEditViewModel model)
    {
        var professions = await _vetService.GetProfessionsAsync();
        model.ProfessionOptions = professions
            .Select(p => new SelectListItem(p.Name, p.Id.ToString()))
            .ToList();

        var treatments = await _treatmentService.GetAllAsync();
        model.TreatmentOptions = treatments
            .Select(t => new SelectListItem(t.Name, t.Id.ToString()))
            .ToList();
    }
}
