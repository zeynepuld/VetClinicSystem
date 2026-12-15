// asi kayitlari (Vaccination) icin veritabani islemlerini tanimlar. controller bu arayuz uzerinden calisir
// bu islemleri sadece Admin ve Veterinarian yapar, yetki kontrolu controller'daki [Authorize] ile yapilir
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IVaccinationService
{
    // id ile tek asi kaydini hayvaniyla birlikte getirir, yoksa null doner
    Task<Vaccination?> GetByIdAsync(int id);

    // hayvanin adi (formlarda gostermek icin). hayvan yoksa null doner
    Task<string?> GetPetNameAsync(int petId);

    Task AddAsync(Vaccination vaccination);

    // asi adi ve tarihler guncellenir, kaydin hayvani degismez. kayit yoksa false doner
    Task<bool> UpdateAsync(Vaccination vaccination);

    // kayit yoksa false doner
    Task<bool> DeleteAsync(int id);
}
