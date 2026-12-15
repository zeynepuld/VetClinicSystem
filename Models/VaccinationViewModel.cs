// asi ekleme ve duzenleme formunun verilerini tasir (over-posting onlemek icin entity yerine kullanilir)
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetClinicSystem.Models;

public class VaccinationViewModel : IValidatableObject
{
    public int Id { get; set; }

    // ekleme formunda gizli alan olarak tasinir. duzenlemede kullanilmaz (hayvan degistirilemez)
    public int PetId { get; set; }

    // sadece gosterim icin
    [ValidateNever]
    public string PetName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Asi adi zorunludur.")]
    [StringLength(100, ErrorMessage = "Asi adi en fazla {1} karakter olabilir.")]
    [Display(Name = "Asi Adi")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapildigi tarih zorunludur.")]
    [Display(Name = "Yapildigi Tarih")]
    public DateOnly? AdministeredDate { get; set; }

    // tek dozluk asilarda bos birakilir
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    // birden fazla alana bakan kurallar. alanlarin kendi kurallari gectikten sonra sunucuda calisir
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (AdministeredDate > today)
        {
            yield return new ValidationResult("Yapildigi tarih gelecekte olamaz.", new[] { nameof(AdministeredDate) });
        }

        if (NextDueDate.HasValue && AdministeredDate.HasValue && NextDueDate <= AdministeredDate)
        {
            yield return new ValidationResult("Sonraki doz tarihi yapildigi tarihten sonra olmalidir.", new[] { nameof(NextDueDate) });
        }
    }
}
