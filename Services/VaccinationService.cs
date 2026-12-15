// IVaccinationService'in uygulamasi. AppDbContext DI ile gelir
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class VaccinationService : IVaccinationService
{
    private readonly AppDbContext _context;

    public VaccinationService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Vaccination?> GetByIdAsync(int id)
    {
        return await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<string?> GetPetNameAsync(int petId)
    {
        return await _context.Pets
            .Where(p => p.Id == petId)
            .Select(p => p.Name)
            .FirstOrDefaultAsync();
    }

    public async Task AddAsync(Vaccination vaccination)
    {
        _context.Vaccinations.Add(vaccination);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Vaccination vaccination)
    {
        // kaydi veritabanindan okuyup sadece formdan gelen alanlari kopyala (PetId degismez)
        var existing = await _context.Vaccinations.FindAsync(vaccination.Id);
        if (existing == null)
        {
            return false;
        }

        existing.VaccineName = vaccination.VaccineName;
        existing.AdministeredDate = vaccination.AdministeredDate;
        existing.NextDueDate = vaccination.NextDueDate;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var vaccination = await _context.Vaccinations.FindAsync(id);
        if (vaccination == null)
        {
            return false;
        }

        _context.Vaccinations.Remove(vaccination);
        await _context.SaveChangesAsync();
        return true;
    }
}
