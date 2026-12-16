// evcil hayvanlar (Pet) icin veritabani islemlerini tanimlar. controller bu arayuz uzerinden calisir
// erisim kurallari da burada uygulanir:
//   gorme              -> Admin ve Veterinarian tum hayvanlar, Member sadece kendi hayvanlari
//   duzenleme ve silme -> Admin tum hayvanlar, Member sadece kendi hayvanlari, Veterinarian hicbiri
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IPetService
{
    // bir uyenin hayvanlari, ada gore sirali
    Task<List<Pet>> GetByOwnerAsync(string ownerId);

    // tum hayvanlar sahip bilgisiyle, ada gore sirali (Admin ve Veterinarian icin)
    Task<List<Pet>> GetAllAsync();

    // hayvani sahibi ve asilariyla getirir
    // kayit yoksa veya kullanicinin gorme yetkisi yoksa null doner (iki durum birbirinden ayirt edilemez)
    Task<Pet?> GetForViewAsync(int id, string userId, string role);

    // duzenleme ve silme sayfalari icin hayvani sahibiyle getirir
    // kayit yoksa veya kullanicinin degistirme yetkisi yoksa null doner
    Task<Pet?> GetForManageAsync(int id, string userId, string role);

    Task AddAsync(Pet pet);

    // ad, tur, irk, dogum tarihi ve kilo guncellenir. sahip ve fotograf degismez
    // kayit yoksa veya yetki yoksa false doner
    Task<bool> UpdateAsync(Pet pet, string userId, string role);

    // bu hayvanin silinmesini engelleyen randevu var mi? (Pending, Approved veya Completed)
    // iptal edilmis ve reddedilmis randevular engel sayilmaz
    Task<bool> HasAppointmentsAsync(int id);

    // kayit veya yetki yoksa ya da silmeyi engelleyen randevusu varsa silmez, false doner
    // silinirken hayvanin iptal edilmis ve reddedilmis randevu kayitlari da silinir (asilar da)
    Task<bool> DeleteAsync(int id, string userId, string role);

    // Member rolundeki kullanicilar, ada gore sirali (Admin'in sahip secimi icin)
    Task<List<AppUser>> GetMembersAsync();

    // bu id'ye sahip bir kullanici var mi ve Member rolunde mi? (formdan gelen sahip secimi icin)
    Task<bool> IsMemberAsync(string userId);
}
