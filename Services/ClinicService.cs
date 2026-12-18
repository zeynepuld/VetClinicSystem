// IClinicService'in uygulamasi. AppDbContext DI ile gelir
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class ClinicService : IClinicService
{
    private readonly AppDbContext _context;

    public ClinicService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Clinic?> GetAsync()
    {
        return await _context.Clinics
            .Include(c => c.WorkingHours)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();
    }

    public bool IsOpenAt(Clinic clinic, DateTime time)
    {
        var day = clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == time.DayOfWeek);
        if (day == null || day.IsClosed)
        {
            return false;
        }

        var now = TimeOnly.FromDateTime(time);
        return now >= day.OpenTime && now < day.CloseTime;
    }

    public async Task<bool> UpdateAsync(string name, string? address, string? phone, List<WorkingHour> workingHours)
    {
        var clinic = await GetAsync();
        if (clinic == null)
        {
            return false;
        }

        clinic.Name = name;
        clinic.Address = address;
        clinic.Phone = phone;

        // her gun, kayitli satiriyla gune gore eslestirilir. o gunun satiri yoksa eklenir
        foreach (var input in workingHours)
        {
            var existing = clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == input.DayOfWeek);
            if (existing == null)
            {
                clinic.WorkingHours.Add(new WorkingHour
                {
                    DayOfWeek = input.DayOfWeek,
                    OpenTime = input.OpenTime,
                    CloseTime = input.CloseTime,
                    IsClosed = input.IsClosed
                });
                continue;
            }

            existing.OpenTime = input.OpenTime;
            existing.CloseTime = input.CloseTime;
            existing.IsClosed = input.IsClosed;
        }

        await _context.SaveChangesAsync();
        return true;
    }
}
