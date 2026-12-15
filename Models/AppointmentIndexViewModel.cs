// randevu listesi sayfasi: yaklasan ve gecmis randevular iki ayri bolumde gosterilir
namespace VetClinicSystem.Models;

public class AppointmentIndexViewModel
{
    // baslangici henuz gelmemis randevular, en yakin once
    public List<Appointment> Upcoming { get; set; } = new();

    // baslangici gecmis randevular, en yeni once
    public List<Appointment> Past { get; set; } = new();
}
