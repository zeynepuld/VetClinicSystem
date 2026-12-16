// IPetService'in uygulamasi. AppDbContext ve UserManager DI ile gelir
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class PetService : IPetService
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public PetService(AppDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<Pet>> GetByOwnerAsync(string ownerId)
    {
        return await _context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<List<Pet>> GetAllAsync()
    {
        return await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Pet?> GetForViewAsync(int id, string userId, string role)
    {
        // asilar en yeniden eskiye sirali gelir
        return await ViewableBy(userId, role)
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations.OrderByDescending(v => v.AdministeredDate))
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Pet?> GetForManageAsync(int id, string userId, string role)
    {
        return await ManageableBy(userId, role)
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddAsync(Pet pet)
    {
        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Pet pet, string userId, string role)
    {
        // kayit yetki filtresinden gecirilerek okunur, sadece formdaki alanlar kopyalanir
        var existing = await GetForManageAsync(pet.Id, userId, role);
        if (existing == null)
        {
            return false;
        }

        existing.Name = pet.Name;
        existing.PetType = pet.PetType;
        existing.Breed = pet.Breed;
        existing.BirthDate = pet.BirthDate;
        existing.WeightKg = pet.WeightKg;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> HasAppointmentsAsync(int id)
    {
        // bekleyen, onaylanmis ve tamamlanmis (muayene gecmisi olan) randevular silmeyi engeller
        return await _context.Appointments.AnyAsync(a => a.PetId == id
            && a.State != AppointmentState.Cancelled
            && a.State != AppointmentState.Rejected);
    }

    public async Task<bool> DeleteAsync(int id, string userId, string role)
    {
        var pet = await GetForManageAsync(id, userId, role);
        if (pet == null)
        {
            return false;
        }

        // aktif veya tamamlanmis randevusu olan hayvan silinmez
        if (await HasAppointmentsAsync(id))
        {
            return false;
        }

        // hayvan-randevu iliskisi Restrict oldugu icin iptal edilmis ve reddedilmis randevu kayitlari
        // hayvandan once silinmeli. hepsi tek SaveChanges ile kaydedilir (biri basarisiz olursa hicbiri silinmez)
        var closedAppointments = await _context.Appointments
            .Where(a => a.PetId == id)
            .ToListAsync();
        _context.Appointments.RemoveRange(closedAppointments);

        // asi kayitlari veritabaninda otomatik silinir (Cascade)
        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<AppUser>> GetMembersAsync()
    {
        var members = await _userManager.GetUsersInRoleAsync("Member");
        return members.OrderBy(u => u.FullName).ToList();
    }

    public async Task<bool> IsMemberAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user != null && await _userManager.IsInRoleAsync(user, "Member");
    }

    // kullanicinin gorebilecegi hayvanlar
    private IQueryable<Pet> ViewableBy(string userId, string role)
    {
        if (role == "Veterinarian")
        {
            return _context.Pets;
        }

        // digerlerinde gorme ve degistirme yetkisi aynidir
        return ManageableBy(userId, role);
    }

    // kullanicinin duzenleyip silebilecegi hayvanlar
    private IQueryable<Pet> ManageableBy(string userId, string role)
    {
        return role switch
        {
            "Admin" => _context.Pets,
            "Member" => _context.Pets.Where(p => p.OwnerId == userId),
            _ => _context.Pets.Where(p => false) // Veterinarian veya bilinmeyen rol: hicbir kayit
        };
    }
}
