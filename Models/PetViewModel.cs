// evcil hayvan ekleme ve duzenleme formunun verilerini tasir (over-posting onlemek icin entity yerine kullanilir)
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinicSystem.Models;

public class PetViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    // nullable: yeni kayit formunda secili tur gelmesin, secilmezse Required mesaji cikar
    [Required(ErrorMessage = "Tur secin.")]
    [Display(Name = "Tur")]
    public PetType? PetType { get; set; }

    [StringLength(50, ErrorMessage = "Irk en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "Dogum tarihi zorunludur.")]
    [Display(Name = "Dogum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    // veritabaninda decimal(5,2): en fazla 999,99
    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 999.99, ErrorMessage = "Kilo {1} ile {2} arasinda olmalidir.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }

    // sadece Admin'in ekleme formunda kullanilir. Member icin sahip sunucuda atanir,
    // duzenlemede sahip degistirilemez (formdan gelse bile kullanilmaz)
    [Display(Name = "Sahip")]
    public string? OwnerId { get; set; }

    // duzenleme formunda sahibin adi, sadece gosterim icin
    [ValidateNever]
    public string OwnerFullName { get; set; } = string.Empty;

    // Admin'in sahip secim kutusunun secenekleri, controller doldurur. formdan gelmez, dogrulanmaz
    [ValidateNever]
    public List<SelectListItem> OwnerOptions { get; set; } = new();

    // alanlarin kendi kurallari gectikten sonra sunucuda calisir
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (BirthDate > today)
        {
            yield return new ValidationResult("Dogum tarihi gelecekte olamaz.", new[] { nameof(BirthDate) });
        }
    }
}
