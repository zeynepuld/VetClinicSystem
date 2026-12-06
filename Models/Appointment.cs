// randevu detaylari tutulur "hangi hayvan, hangi islem, hangi veteriner, ne zaman, randevudurumu" seklinde.
using Microsoft.EntityFrameworkCore;

namespace VetClinicSystem.Models;

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    public int TreatmentId { get; set; }
    public Treatment Treatment { get; set; } = null!;

    public int VetId { get; set; }
    public Vet Vet { get; set; } = null!;

    public DateTime StartTime { get; set; }

    // randevu olusturulurken treatmenttan kopyalanacak
    public int DurationMinutes { get; set; }

    [Precision(10, 2)]
    public decimal Price { get; set; }

    public AppointmentState State { get; set; } = AppointmentState.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ExamNote? ExamNote { get; set; }
}