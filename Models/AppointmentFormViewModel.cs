// randevu olusturma ve duzenleme formunun ortak verilerini tasir (over-posting onlemek icin entity yerine kullanilir)
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinicSystem.Models;

public class AppointmentFormViewModel
{
    // sadece duzenlemede dolu
    public int Id { get; set; }

    // nullable: formda secili deger gelmesin, secilmezse Required mesaji cikar
    // duzenlemede hayvan degistirilemez, formdan gelen deger kullanilmaz
    [Required(ErrorMessage = "Hayvan secin.")]
    [Display(Name = "Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Islem secin.")]
    [Display(Name = "Islem")]
    public int? TreatmentId { get; set; }

    [Required(ErrorMessage = "Veteriner secin.")]
    [Display(Name = "Veteriner")]
    public int? VetId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Saat secin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Time { get; set; }

    // --- asagidakiler sadece gosterim icin, controller doldurur. formdan gelmez, dogrulanmaz ---

    // duzenleme formunda hayvanin adi
    [ValidateNever]
    public string PetName { get; set; } = string.Empty;

    // duzenleme formunda: yeni tarih en gec bu gun olabilir (mevcut tarih + 7 gun)
    [ValidateNever]
    public DateOnly? MaxDate { get; set; }

    // acilir liste secenekleri
    [ValidateNever]
    public List<SelectListItem> PetOptions { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> TreatmentOptions { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> VetOptions { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> TimeOptions { get; set; } = new();

    // formun altindaki bilgi tablolari: klinik calisma saatleri, veterinerlerin musaitlikleri ve islemleri
    [ValidateNever]
    public List<WorkingHour> WorkingHours { get; set; } = new();

    [ValidateNever]
    public List<Vet> Vets { get; set; } = new();
}
