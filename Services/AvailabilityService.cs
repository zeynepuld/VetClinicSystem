// IAvailabilityService'in uygulamasi. AppDbContext DI ile gelir
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly AppDbContext _context;

    public AvailabilityService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Availability>> GetByVetAsync(int vetId)
    {
        var list = await _context.Availabilities
            .AsNoTracking()
            .Where(a => a.VetId == vetId)
            .ToListAsync();

        // DayOfWeek'te pazar = 0, ekranda pazartesiden baslamak icin bellekte siralanir
        return list
            .OrderBy(a => DayNames.Order(a.DayOfWeek))
            .ThenBy(a => a.StartTime)
            .ToList();
    }

    public async Task<bool> HasOverlapAsync(int vetId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        // iki aralik, biri digeri bitmeden basliyorsa cakisir
        // ornek: 09:00-12:00 ile 11:00-13:00 cakisir, 09:00-12:00 ile 12:00-15:00 cakismaz
        return await _context.Availabilities.AnyAsync(a =>
            a.VetId == vetId &&
            a.DayOfWeek == day &&
            a.StartTime < end &&
            start < a.EndTime);
    }

    public async Task AddAsync(Availability availability)
    {
        _context.Availabilities.Add(availability);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int vetId, int availabilityId)
    {
        var availability = await _context.Availabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VetId == vetId);
        if (availability == null)
        {
            return false;
        }

        _context.Availabilities.Remove(availability);
        await _context.SaveChangesAsync();
        return true;
    }
}
