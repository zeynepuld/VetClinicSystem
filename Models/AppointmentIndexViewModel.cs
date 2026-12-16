// randevu listesi sayfasi: yaklasan ve gecmis randevular iki ayri bolumde gosterilir
namespace VetClinicSystem.Models;

public class AppointmentIndexViewModel
{
    // sadece Veterinarian icin: baslangici gelmemis, onay bekleyen randevular, en yakin once
    // (bunlar Upcoming listesinde tekrar gosterilmez)
    public List<Appointment> PendingApproval { get; set; } = new();

    // baslangici henuz gelmemis randevular, en yakin once
    public List<Appointment> Upcoming { get; set; } = new();

    // baslangici gecmis randevular, en yeni once
    public List<Appointment> Past { get; set; } = new();
}
