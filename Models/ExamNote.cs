// muayene notu. bir randevu tamamlandiktan sonra veterinerin yazdigi not
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetClinicSystem.Models;

public class ExamNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    [Required, StringLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? TreatmentPlan { get; set; }

    [Precision(5, 2)]
    public decimal? WeightKg { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}