// randevular (Appointment) icin veritabani islemlerini ve randevu kurallarini tanimlar
// tum kurallar burada uygulanir; controller (ileride REST API ve MCP de) sadece bu servisi cagirir
// erisim kurallari:
//   gorme               -> Admin tum randevular, Veterinarian sadece kendi randevulari,
//                          Member sadece kendi hayvanlarinin randevulari
//   olusturma/duzenleme -> Admin tum hayvanlar, Member sadece kendi hayvanlari, Veterinarian hicbiri
//   onay/red            -> Admin tum randevularda, Veterinarian sadece kendi randevusunda
//   tamamlama           -> sadece randevunun veterineri
//   silme               -> sadece Admin, muayene notu olan (Completed) randevu haric
using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IAppointmentService
{
    // uyenin kendi hayvanlarinin randevulari, baslangic zamanina gore (en yakin once)
    Task<List<Appointment>> GetByOwnerAsync(string ownerId);

    // tum randevular sahip bilgisiyle, baslangic zamanina gore (en yakin once). Admin icin
    Task<List<Appointment>> GetAllAsync();

    // giris yapan veterinerin Vet kaydi (hesabin UserId'si ile), yoksa null
    Task<Vet?> GetVetByUserIdAsync(string userId);

    // giris yapan veterinerin kendi randevulari sahip bilgisiyle, baslangic zamanina gore (en yakin once)
    // hesaba bagli Vet kaydi yoksa bos liste
    Task<List<Appointment>> GetByVetUserAsync(string userId);

    // kullanicinin gorebilecegi tum randevular (gorme kurali: Admin hepsi, Veterinarian kendi, Member kendi hayvanlari)
    // hayvan, islem ve veterinerle, baslangic zamanina gore (en yakin once). REST API listesi icin
    Task<List<Appointment>> GetViewableAsync(string userId, string role);

    // hayvanin tamamlanmis randevulari muayene notlariyla, en yeni once (hayvan detay sayfasi icin)
    // erisim kontrolu yapmaz: cagiran once hayvani yetki filtresiyle getirmis olmali
    Task<List<Appointment>> GetHistoryForPetAsync(int petId);

    // randevuyu hayvan, sahip, islem, veteriner ve muayene notuyla getirir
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

    // CreateAsync ile ayni kurallar; ek olarak yeni randevunun Id'sini de dondurur (REST API'nin Location basligi icin)
    // basarili ise Error null ve Id dolu, degilse Error dolu ve Id 0
    Task<(ValidationResult? Error, int Id)> CreateWithIdAsync(int petId, int treatmentId, int vetId,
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

    // --- silme: sadece Admin. muayene notu olan (Completed) randevu silinemez ---
    // diger durumlar (Pending, Approved, Rejected, Cancelled) silinebilir

    // silinebilir mi? silinebilirse null, degilse ekranda gosterilecek mesaj
    // (randevu ExamNote ile yuklenmemis olsa da Completed durumu engel sayilir)
    string? GetDeleteBlockReason(Appointment appointment, string role);

    // GetDeleteBlockReason null ise true (Sil butonunu gostermek icin)
    bool CanDelete(Appointment appointment, string role);

    // randevuyu veritabanindan tamamen siler. basarili ise null, degilse ekranda gosterilecek mesaj
    Task<string?> DeleteAsync(int id, string role);

    // --- onay, red ve tamamlama: basarili ise null, degilse ekranda gosterilecek mesaj ---
    // onay ve red: Admin (tum randevular) veya randevunun veterineri. tamamlama: sadece randevunun veterineri

    // ekranda buton gostermek icin senkron kontroller (veritabanina gitmez; randevu Vet ile yuklenmis olmali)
    bool CanApprove(Appointment appointment, string userId, string role);
    bool CanReject(Appointment appointment, string userId, string role);
    bool CanComplete(Appointment appointment, string userId, string role);

    // sadece Pending ve baslangici gelecekte ise -> Approved
    Task<string?> ApproveAsync(int id, string userId, string role);

    // sadece Pending ise -> Rejected
    Task<string?> RejectAsync(int id, string userId, string role);

    // sadece Approved ve randevu gunu bugun veya gecmisse -> Completed
    // ayni kayitta (tek SaveChanges) muayene notu olusturulur. bir randevunun en fazla bir notu olabilir
    // kilo girildiyse hayvanin kilosu da bu degerle guncellenir
    Task<string?> CompleteAsync(int id, string userId, string role,
        string diagnosis, string? treatmentPlan, decimal? weightKg);
}
