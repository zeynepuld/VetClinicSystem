// veteriner duzenleme formunun verilerini tasir
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinicSystem.Models;

public class VetEditViewModel
{
    public int Id { get; set; }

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

    // yeni fotograf secilirse eskisinin yerine gecer (eski dosya silinir)
    [ImageFile]
    [Display(Name = "Fotograf")]
    public IFormFile? Photo { get; set; }

    // isaretlenirse mevcut fotograf kaldirilir, bas harfler gosterilir
    [Display(Name = "Fotografi kaldir")]
    public bool RemovePhoto { get; set; }

    // sadece formda mevcut fotografi gostermek icin. kaydederken kullanilmaz (servis veritabanindakine bakar)
    [ValidateNever]
    public string? CurrentPhotoPath { get; set; }

    // sadece gosterim icin, bu formdan degistirilmez
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    // formdan gelen secimler
    [Display(Name = "Uzmanlik Alanlari")]
    public List<int> SelectedProfessionIds { get; set; } = new();

    [Display(Name = "Yapabildigi Islemler")]
    public List<int> SelectedTreatmentIds { get; set; } = new();

    // secim kutularinin secenekleri, controller doldurur. formdan gelmez, dogrulanmaz
    [ValidateNever]
    public List<SelectListItem> ProfessionOptions { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> TreatmentOptions { get; set; } = new();
}
