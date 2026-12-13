// veterinerin haftalik musaitlik araliklari (Availability) icin veritabani islemleri
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IAvailabilityService
{
    // veterinerin araliklari, pazartesiden pazara ve baslangic saatine gore sirali
    Task<List<Availability>> GetByVetAsync(int vetId);

    // ayni gunde bu aralikla cakisan kayit var mi? (uc uca eklenen araliklar cakisma sayilmaz)
    Task<bool> HasOverlapAsync(int vetId, DayOfWeek day, TimeOnly start, TimeOnly end);

    Task AddAsync(Availability availability);

    // aralik bu veterinere ait degilse veya yoksa silmez, false doner
    Task<bool> DeleteAsync(int vetId, int availabilityId);
}
