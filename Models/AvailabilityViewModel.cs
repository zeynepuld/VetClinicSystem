// veterinerin musaitlik sayfasi: mevcut araliklarin listesi ve yeni aralik ekleme formu
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetClinicSystem.Models;

public class AvailabilityViewModel
{
    public int VetId { get; set; }

    // sadece gosterim icin
    [ValidateNever]
    public string VetFullName { get; set; } = string.Empty;

    [ValidateNever]
    public List<Availability> Availabilities { get; set; } = new();

    // yeni aralik formu (nullable: bos birakilirsa Required mesaji cikar)
    [Required(ErrorMessage = "Gun secin.")]
    [Display(Name = "Gun")]
    public DayOfWeek? DayOfWeek { get; set; }

    [Required(ErrorMessage = "Baslangic saati zorunludur.")]
    [Display(Name = "Baslangic")]
    public TimeOnly? StartTime { get; set; }

    [Required(ErrorMessage = "Bitis saati zorunludur.")]
    [Display(Name = "Bitis")]
    public TimeOnly? EndTime { get; set; }
}
