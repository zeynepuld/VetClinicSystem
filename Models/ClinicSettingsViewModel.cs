// klinik ayarlari formunun verilerini tasir: klinik bilgileri ve 7 gunun calisma saatleri
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class ClinicSettingsViewModel
{
    [Required(ErrorMessage = "Klinik adi zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adi en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik Adi")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Adres en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [StringLength(20, ErrorMessage = "Telefon en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    // pazartesiden pazara 7 satir
    public List<WorkingHourViewModel> WorkingHours { get; set; } = new();
}
