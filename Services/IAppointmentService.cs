// randevular (Appointment) icin veritabani islemlerini ve randevu kurallarini tanimlar
// tum kurallar burada uygulanir; controller (ileride REST API ve MCP de) sadece bu servisi cagirir
// erisim kurallari:
//   gorme               -> Admin ve Veterinarian tum randevular, Member sadece kendi hayvanlarinin randevulari
//   olusturma/duzenleme -> Admin tum hayvanlar, Member sadece kendi hayvanlari, Veterinarian hicbiri
using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IAppointmentService
{
    // uyenin kendi hayvanlarinin randevulari, baslangic zamanina gore (en yakin once)
    Task<List<Appointment>> GetByOwnerAsync(string ownerId);

    // tum randevular sahip bilgisiyle, baslangic zamanina gore (en yakin once). Admin ve Veterinarian icin
    Task<List<Appointment>> GetAllAsync();

    // randevuyu hayvan, sahip, islem ve veterinerle getirir
    // kayit yoksa veya kullanicinin gorme yetkisi yoksa null doner (iki durum birbirinden ayirt edilemez)
    Task<Appointment?> GetForViewAsync(int id, string userId, string role);

    // duzenleme icin randevuyu getirir. kayit yoksa veya degistirme yetkisi yoksa null doner (cagiran NotFound dondurur)
    Task<Appointment?> GetForManageAsync(int id, string userId, string role);

    // kural 1: randevu alinabilecek hayvan. Admin icin herhangi bir hayvan, Member icin sadece kendi hayvani
    // hayvan yoksa veya kullaniciya ait degilse null doner (cagiran NotFound dondurur)
    Task<Pet?> GetBookablePetAsync(int petId, string userId, string role);

    // bilgi tablosu icin: veterinerler, yaptiklari islemler ve haftalik musaitlikleriyle, ada gore sirali
    Task<List<Vet>> GetVetsWithScheduleAsync();

    // randevu bu kullanici tarafindan degistirilebilir mi? degistirilebilirse null,
    // degilse ekranda gosterilecek mesaj doner:
    //   - sadece Pending veya Approved randevu degistirilebilir
    //   - Member icin baslangica 24 saatten fazla olmali (Admin icin bu sinir yok)
    //   - Veterinarian degistiremez
    string? GetEditBlockReason(Appointment appointment, string role);

    // iptal icin ayni kurallar, mesaj "iptal edilemez" ile biter
    string? GetCancelBlockReason(Appointment appointment, string role);

    // duzenleme ve iptal kurallari ayni oldugu icin: GetEditBlockReason null ise true (butonlari gostermek icin)
    bool CanModify(Appointment appointment, string role);

    // Member icin: randevu aktif (Pending veya Approved), henuz baslamamis ama 24 saatten az kalmis mi?
    // arayuzde butonlar yerine "klinigi arayin" notu gostermek icin
    bool IsTooLateForMember(Appointment appointment, string role);

    // yeni randevu: kural 1-7 kontrol edilir, gecerse sure ve ucret islemden kopyalanir, durum Pending olur
    // basarili ise null, degilse hatanin yazilacagi alan ve mesaj doner
    Task<ValidationResult?> CreateAsync(int petId, int treatmentId, int vetId,
        DateOnly date, TimeOnly time, string userId, string role);

    // randevu duzenleme: yetki, durum ve 24 saat (GetEditBlockReason) ile kural 2-8 kontrol edilir
    // islem, veteriner veya baslangic degistiyse sure ve ucret yeni islemden kopyalanir, durum tekrar Pending olur
    // hicbiri degismediyse kayit oldugu gibi kalir. hayvan degismez
    // basarili ise null, degilse hatanin yazilacagi alan ve mesaj doner (alan bos ise genel hata)
    Task<ValidationResult?> UpdateAsync(int id, int treatmentId, int vetId,
        DateOnly date, TimeOnly time, string userId, string role);

    // randevu iptali: yetki, durum ve 24 saat (GetCancelBlockReason) kontrol edilir
    // kayit silinmez, durum Cancelled olur. basarili ise null, degilse ekranda gosterilecek mesaj doner
    Task<string?> CancelAsync(int id, string userId, string role);
}
