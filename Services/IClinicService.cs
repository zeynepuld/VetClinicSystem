// klinik bilgileri ve haftalik calisma saatleri icin veritabani islemleri
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IClinicService
{
    // klinigi calisma saatleriyle birlikte getirir (sistemde tek klinik var), yoksa null
    Task<Clinic?> GetAsync();

    // klinik verilen anda acik mi? o gunun satiri yoksa veya gun kapaliysa false
    // acilis saati dahil, kapanis saati haric (09:00 acik, 18:00 kapali)
    bool IsOpenAt(Clinic clinic, DateTime time);

    // ad, adres, telefon ve gunlerin saatlerini gunceller. klinik yoksa false
    Task<bool> UpdateAsync(string name, string? address, string? phone, List<WorkingHour> workingHours);
}
