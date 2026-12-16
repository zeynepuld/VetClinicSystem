// randevu tamamlama formunun verilerini tasir: randevu ozeti (sadece gosterim) ve muayene notu alanlari
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetClinicSystem.Models;

public class ExamNoteViewModel
{
    public int AppointmentId { get; set; }

    // --- randevu ozeti: controller veritabanindan doldurur, formdan gelmez, dogrulanmaz ---
    [ValidateNever]
    public string PetName { get; set; } = string.Empty;

    [ValidateNever]
    public string OwnerName { get; set; } = string.Empty;

    [ValidateNever]
    public string TreatmentName { get; set; } = string.Empty;

    [ValidateNever]
    public DateTime StartTime { get; set; }

    // --- muayene notu ---
    [Required(ErrorMessage = "Tani zorunludur.")]
    [StringLength(1000, ErrorMessage = "Tani en fazla {1} karakter olabilir.")]
    [Display(Name = "Tani")]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Tedavi plani en fazla {1} karakter olabilir.")]
    [Display(Name = "Tedavi Plani")]
    public string? TreatmentPlan { get; set; }

    // bos birakilabilir. girilirse hayvanin kayitli kilosu da guncellenir. veritabaninda decimal(5,2)
    [Range(0.01, 999.99, ErrorMessage = "Kilo {1} ile {2} arasinda olmalidir.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }
}
