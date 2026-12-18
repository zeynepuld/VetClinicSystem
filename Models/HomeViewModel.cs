// ana sayfanin (Home/Index) verileri. HomeController servislerden doldurur
namespace VetClinicSystem.Models;

public class HomeViewModel
{
    // klinik bilgileri (Clinic tablosu). bos ise view sabit bir deger gosterir
    public string? Address { get; set; }
    public string? Phone { get; set; }

    // calisma saatleri karti: pazartesiden pazara, bugun vurgulanir
    public List<WorkingHour> WorkingHours { get; set; } = new();
    public DayOfWeek Today { get; set; }
    public bool IsOpenNow { get; set; }

    // "Hemen randevu al" secimleri ve Hizmetlerimiz listesi
    public List<Treatment> Treatments { get; set; } = new();

    // "Hemen randevu al" secimi ve Ekip Uyelerimiz kartlari (uzmanliklariyla)
    public List<Vet> Vets { get; set; } = new();

    // tarih seciminde gecmis gunler secilemesin (input min)
    public DateOnly MinDate { get; set; }
}
