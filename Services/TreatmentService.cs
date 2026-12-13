// ITreatmentService'in uygulamasi. AppDbContext DI ile gelir
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class TreatmentService : ITreatmentService
{
    private readonly AppDbContext _context;

    public TreatmentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Treatment>> GetAllAsync()
    {
        // sadece listelenecek, degisiklik takibine gerek yok
        return await _context.Treatments
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<Treatment?> GetByIdAsync(int id)
    {
        return await _context.Treatments.FindAsync(id);
    }

    public async Task AddAsync(Treatment treatment)
    {
        _context.Treatments.Add(treatment);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Treatment treatment)
    {
        // kaydi veritabanindan okuyup sadece formdan gelen alanlari kopyala
        var existing = await _context.Treatments.FindAsync(treatment.Id);
        if (existing == null)
        {
            return false;
        }

        existing.Name = treatment.Name;
        existing.Description = treatment.Description;
        existing.DurationMinutes = treatment.DurationMinutes;
        existing.Price = treatment.Price;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> HasAppointmentsAsync(int id)
    {
        // Treatment sinifinda Appointments listesi yok, randevu tablosundan kontrol edilir
        return await _context.Appointments.AnyAsync(a => a.TreatmentId == id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var treatment = await _context.Treatments.FindAsync(id);
        if (treatment == null)
        {
            return false;
        }

        // randevusu olan islem silinmez
        if (await HasAppointmentsAsync(id))
        {
            return false;
        }

        _context.Treatments.Remove(treatment);
        await _context.SaveChangesAsync();
        return true;
    }
}
