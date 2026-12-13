// islemler (Treatment) icin veritabani islemlerini tanimlar. controller bu arayuz uzerinden calisir
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface ITreatmentService
{
    // tum islemleri ada gore sirali getirir
    Task<List<Treatment>> GetAllAsync();

    // id ile tek islem getirir, yoksa null doner
    Task<Treatment?> GetByIdAsync(int id);

    Task AddAsync(Treatment treatment);

    // kayit bulunamazsa false doner
    Task<bool> UpdateAsync(Treatment treatment);

    // bu isleme bagli randevu var mi?
    Task<bool> HasAppointmentsAsync(int id);

    // kayit yoksa veya isleme bagli randevu varsa silmez, false doner
    Task<bool> DeleteAsync(int id);
}
