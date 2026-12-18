// yeni veteriner formunun verilerini tasir: hem Vet kaydi hem giris hesabi icin
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class VetCreateViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Unvan en fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Title { get; set; }

    [StringLength(300, ErrorMessage = "Kisa aciklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Kisa aciklama")]
    public string? Bio { get; set; }

    // istege bagli fotograf (jpg, png, webp; en fazla 2 MB)
    [ImageFile]
    [Display(Name = "Fotograf")]
    public IFormFile? Photo { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Gecerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Sifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Sifre en az {2} karakter olmalidir.")]
    [DataType(DataType.Password)]
    [Display(Name = "Sifre")]
    public string Password { get; set; } = string.Empty;
}
