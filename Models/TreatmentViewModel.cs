// islem ekleme ve duzenleme formunun verilerini tasir (over-posting onlemek icin entity yerine kullanilir)
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class TreatmentViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Islem adi zorunludur.")]
    [StringLength(100, ErrorMessage = "Islem adi en fazla {1} karakter olabilir.")]
    [Display(Name = "Islem Adi")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Aciklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Aciklama")]
    public string? Description { get; set; }

    // nullable: yeni kayit formunda kutu bos gelsin ("0" yazmasin), bos birakilirsa Required mesaji cikar
    [Required(ErrorMessage = "Sure zorunludur.")]
    [Range(5, 480, ErrorMessage = "Sure {1} ile {2} dakika arasinda olmalidir.")]
    [Display(Name = "Sure (dk)")]
    public int? DurationMinutes { get; set; }

    [Required(ErrorMessage = "Ucret zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Ucret {1} ile {2} arasinda olmalidir.")]
    [Display(Name = "Ucret (TL)")]
    public decimal? Price { get; set; }
}
