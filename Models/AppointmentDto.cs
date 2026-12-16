// REST API'nin dondurdugu randevu bilgisi. sahip bilgisi verilmez
namespace VetClinicSystem.Models;

public class AppointmentDto
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;

    public int TreatmentId { get; set; }
    public string TreatmentName { get; set; } = string.Empty;

    public int VetId { get; set; }
    public string VetName { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    // durum metin olarak: Pending, Approved, Rejected, Completed, Cancelled
    public string State { get; set; } = string.Empty;

    // randevu Pet, Treatment ve Vet ile yuklenmis olmali
    public static AppointmentDto From(Appointment appointment)
    {
        return new AppointmentDto
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            PetName = appointment.Pet.Name,
            TreatmentId = appointment.TreatmentId,
            TreatmentName = appointment.Treatment.Name,
            VetId = appointment.VetId,
            VetName = appointment.Vet.FullName,
            StartTime = appointment.StartTime,
            EndTime = appointment.StartTime.AddMinutes(appointment.DurationMinutes),
            DurationMinutes = appointment.DurationMinutes,
            Price = appointment.Price,
            State = appointment.State.ToString()
        };
    }
}
