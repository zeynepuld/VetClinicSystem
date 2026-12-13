// klinik bilgileri ve haftalik calisma saatleri icin veritabani islemleri
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IClinicService
{
    // klinigi calisma saatleriyle birlikte getirir (sistemde tek klinik var), yoksa null
    Task<Clinic?> GetAsync();

    // ad, adres, telefon ve gunlerin saatlerini gunceller. klinik yoksa false
    Task<bool> UpdateAsync(string name, string? address, string? phone, List<WorkingHour> workingHours);
}
