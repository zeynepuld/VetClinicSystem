// evcil hayvanlarin listelenmesi, detayi, eklenmesi, duzenlenmesi ve silinmesi
// Member sadece kendi hayvanlarini, Admin ve Veterinarian tum hayvanlari gorur
// ekleme, duzenleme ve silme: Admin ve hayvanin sahibi olan Member
// baskasinin hayvanina id ile girilirse NotFound doner (kaydin varligi belli olmasin)
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly IPetService _petService;
    private readonly IAppointmentService _appointmentService;
    private readonly UserManager<AppUser> _userManager;

    public PetsController(IPetService petService, IAppointmentService appointmentService,
        UserManager<AppUser> userManager)
    {
        _petService = petService;
        _appointmentService = appointmentService;
        _userManager = userManager;
    }

    // GET: /Pets
    public async Task<IActionResult> Index()
    {
        var role = CurrentRole();

        List<Pet> pets;
        if (role == "Admin" || role == "Veterinarian")
        {
            pets = await _petService.GetAllAsync();
        }
        else if (role == "Member")
        {
            pets = await _petService.GetByOwnerAsync(CurrentUserId());
        }
        else
        {
            pets = new List<Pet>();
        }

        return View(pets);
    }

    // GET: /Pets/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetForViewAsync(id, CurrentUserId(), CurrentRole());
        if (pet == null)
        {
            return NotFound();
        }

        // hayvani gorebilen herkes muayene gecmisini de gorur (erisim yukarida hayvan icin kontrol edildi)
        ViewData["History"] = await _appointmentService.GetHistoryForPetAsync(pet.Id);
        return View(pet);
    }

    // GET: /Pets/Create
    [HttpGet]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Create()
    {
        var model = new PetViewModel();
        if (CurrentRole() == "Admin")
        {
            await FillOwnerOptionsAsync(model);
        }
        return View(model);
    }

    // POST: /Pets/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Create(PetViewModel model)
    {
        var isAdmin = CurrentRole() == "Admin";

        string ownerId;
        if (isAdmin)
        {
            // formdan gelen secime guvenilmez: kullanici var mi ve Member mi diye kontrol edilir
            ownerId = model.OwnerId ?? string.Empty;
            if (string.IsNullOrEmpty(ownerId))
            {
                ModelState.AddModelError(nameof(model.OwnerId), "Sahip secin.");
            }
            else if (!await _petService.IsMemberAsync(ownerId))
            {
                ModelState.AddModelError(nameof(model.OwnerId), "Gecerli bir sahip secin.");
            }
        }
        else
        {
            // Member: formdan OwnerId gelse bile kullanilmaz, sahip giris yapan kullanicidir
            ownerId = CurrentUserId();
        }

        if (!ModelState.IsValid)
        {
            if (isAdmin)
            {
                await FillOwnerOptionsAsync(model);
            }
            return View(model);
        }

        var pet = new Pet
        {
            Name = model.Name,
            PetType = model.PetType!.Value, // Required oldugu icin burada bos olamaz
            Breed = model.Breed,
            BirthDate = model.BirthDate!.Value,
            WeightKg = model.WeightKg!.Value,
            OwnerId = ownerId
        };

        await _petService.AddAsync(pet);
        TempData["Success"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Pets/Edit/5
    [HttpGet]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetForManageAsync(id, CurrentUserId(), CurrentRole());
        if (pet == null)
        {
            return NotFound();
        }

        var model = new PetViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            PetType = pet.PetType,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            OwnerFullName = pet.Owner.FullName
        };
        return View(model);
    }

    // POST: /Pets/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Edit(int id, PetViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        // yetki dogrulamadan once kontrol edilir: baskasinin hayvani icin hata mesaji bile gosterilmez
        var existing = await _petService.GetForManageAsync(id, CurrentUserId(), CurrentRole());
        if (existing == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            // sahip adi formdan alinmaz, veritabanindan tekrar yazilir
            model.OwnerFullName = existing.Owner.FullName;
            return View(model);
        }

        // OwnerId kopyalanmaz: sahip degistirilemez
        var pet = new Pet
        {
            Id = model.Id,
            Name = model.Name,
            PetType = model.PetType!.Value,
            Breed = model.Breed,
            BirthDate = model.BirthDate!.Value,
            WeightKg = model.WeightKg!.Value
        };

        var updated = await _petService.UpdateAsync(pet, CurrentUserId(), CurrentRole());
        if (!updated)
        {
            return NotFound();
        }

        TempData["Success"] = "Evcil hayvan guncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Pets/Delete/5 -> onay sayfasi
    [HttpGet]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetForManageAsync(id, CurrentUserId(), CurrentRole());
        if (pet == null)
        {
            return NotFound();
        }
        return View(pet);
    }

    // POST: /Pets/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Member")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await _petService.GetForManageAsync(id, CurrentUserId(), CurrentRole());
        if (pet == null)
        {
            return NotFound();
        }

        // bekleyen, onaylanmis veya tamamlanmis randevusu olan hayvan silinmez, mesaj gosterilir
        if (await _petService.HasAppointmentsAsync(id))
        {
            TempData["Error"] = "Bu hayvanin bekleyen, onaylanmis veya tamamlanmis randevulari oldugu icin silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var deleted = await _petService.DeleteAsync(id, CurrentUserId(), CurrentRole());
        if (!deleted)
        {
            TempData["Error"] = "Evcil hayvan silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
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

    // Admin'in ekleme formundaki sahip secim kutusunu Member rolundeki kullanicilarla doldurur
    private async Task FillOwnerOptionsAsync(PetViewModel model)
    {
        var members = await _petService.GetMembersAsync();
        model.OwnerOptions = members
            .Select(u => new SelectListItem($"{u.FullName} ({u.Email})", u.Id))
            .ToList();
    }
}
