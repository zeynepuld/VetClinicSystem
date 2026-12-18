// IVetService'in uygulamasi. AppDbContext, UserManager ve IVetPhotoService DI ile gelir
// not: UserManager da ayni istekte ayni AppDbContext'i kullanir, bu yuzden
// asagidaki transaction'lar hem Identity tablolarini hem Vets tablosunu kapsar
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class VetService : IVetService
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;
    private readonly IVetPhotoService _photoService;

    public VetService(AppDbContext context, UserManager<AppUser> userManager, IVetPhotoService photoService)
    {
        _context = context;
        _userManager = userManager;
        _photoService = photoService;
    }

    public async Task<List<Vet>> GetAllAsync()
    {
        return await _context.Vets
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Professions)
            .Include(v => v.Treatments)
            .OrderBy(v => v.FullName)
            .ToListAsync();
    }

    public async Task<Vet?> GetByIdAsync(int id)
    {
        return await _context.Vets
            .Include(v => v.User)
            .Include(v => v.Professions)
            .Include(v => v.Treatments)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<List<Profession>> GetProfessionsAsync()
    {
        return await _context.Professions
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<IdentityResult> CreateAsync(string fullName, string? title, string? bio, IFormFile? photo,
        string email, string password)
    {
        // commit edilmezse (erken return) using bitince otomatik geri alinir
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return result;
        }

        result = await _userManager.AddToRoleAsync(user, "Veterinarian");
        if (!result.Succeeded)
        {
            return result;
        }

        // fotograf secildiyse diske kaydedilir (hesap basariyla acildiktan sonra)
        string? photoPath = null;
        if (photo != null)
        {
            photoPath = await _photoService.SaveAsync(photo);
        }

        try
        {
            // FullName iki tabloya da ayni deger olarak yazilir
            _context.Vets.Add(new Vet
            {
                FullName = fullName,
                Title = title,
                Bio = bio,
                PhotoPath = photoPath,
                UserId = user.Id
            });
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            // veritabanina yazilamadiysa diskte sahipsiz dosya kalmasin
            _photoService.Delete(photoPath);
            throw;
        }
        return IdentityResult.Success;
    }

    public async Task<bool> UpdateAsync(int id, string fullName, string? title, string? bio, IFormFile? photo,
        bool removePhoto, List<int> professionIds, List<int> treatmentIds)
    {
        var vet = await GetByIdAsync(id);
        if (vet == null)
        {
            return false;
        }

        vet.FullName = fullName;
        vet.Title = title;
        vet.Bio = bio;

        // ad degisirse hesaptaki ad da degissin (ayni SaveChanges ile kaydedilir)
        if (vet.User != null)
        {
            vet.User.FullName = fullName;
        }

        // secilen uzmanliklar ve islemler veritabanindan okunur, listeler yeniden kurulur
        // EF ara tablolarda (ProfessionVet, TreatmentVet) sadece farki ekler/siler
        var professions = await _context.Professions
            .Where(p => professionIds.Contains(p.Id))
            .ToListAsync();
        var treatments = await _context.Treatments
            .Where(t => treatmentIds.Contains(t.Id))
            .ToListAsync();

        vet.Professions.Clear();
        foreach (var profession in professions)
        {
            vet.Professions.Add(profession);
        }

        vet.Treatments.Clear();
        foreach (var treatment in treatments)
        {
            vet.Treatments.Add(treatment);
        }

        // fotograf: yeni dosya secildiyse o gecer, secilmedi ama "kaldir" isaretlendiyse fotograf kalkar
        var oldPhotoPath = vet.PhotoPath;
        string? newPhotoPath = null;
        if (photo != null)
        {
            newPhotoPath = await _photoService.SaveAsync(photo);
            vet.PhotoPath = newPhotoPath;
        }
        else if (removePhoto)
        {
            vet.PhotoPath = null;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            // kayit basarisizsa yeni yuklenen dosya silinir, eskisi yerinde kalir
            _photoService.Delete(newPhotoPath);
            throw;
        }

        // kayit basarili: fotograf degistiyse veya kaldirildiysa eski dosya diskten silinir
        if (vet.PhotoPath != oldPhotoPath)
        {
            _photoService.Delete(oldPhotoPath);
        }
        return true;
    }

    public async Task<bool> HasAppointmentsAsync(int id)
    {
        return await _context.Appointments.AnyAsync(a => a.VetId == id);
    }

    public async Task<bool> HasOwnedPetsAsync(int id)
    {
        var userId = await _context.Vets
            .Where(v => v.Id == id)
            .Select(v => v.UserId)
            .FirstOrDefaultAsync();

        if (userId == null)
        {
            return false;
        }
        return await _context.Pets.AnyAsync(p => p.OwnerId == userId);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var vet = await _context.Vets.FindAsync(id);
        if (vet == null)
        {
            return false;
        }

        // randevusu olan veteriner silinmez
        if (await HasAppointmentsAsync(id))
        {
            return false;
        }

        // hesabina kayitli hayvan varsa hesap silinemez (Pet.Owner iliskisi Restrict)
        if (await HasOwnedPetsAsync(id))
        {
            return false;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // 1) Vet kaydi silinir. musaitlik saatleri ve ara tablo kayitlari veritabaninda otomatik silinir (Cascade)
        var userId = vet.UserId;
        var photoPath = vet.PhotoPath;
        _context.Vets.Remove(vet);
        await _context.SaveChangesAsync();

        // 2) bagli giris hesabi silinir (rolleri Identity tarafindan otomatik silinir)
        if (userId != null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    return false; // commit edilmedigi icin Vet silme islemi de geri alinir
                }
            }
        }

        await transaction.CommitAsync();

        // 3) veritabanindan silindikten sonra fotograf dosyasi da silinir
        _photoService.Delete(photoPath);
        return true;
    }
}
