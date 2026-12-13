// klinik ayarlari formunda bir gunun satiri: acilis, kapanis ve kapali isareti
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class WorkingHourViewModel
{
    // formda gizli alan olarak tasinir, gun adi ekranda DayNames ile yazilir
    public DayOfWeek DayOfWeek { get; set; }

    // kapali gunlerde de saat saklanir (gun tekrar acilirsa kullanilir), bu yuzden her zaman zorunlu
    [Required(ErrorMessage = "Acilis saati zorunludur.")]
    [Display(Name = "Acilis")]
    public TimeOnly? OpenTime { get; set; }

    [Required(ErrorMessage = "Kapanis saati zorunludur.")]
    [Display(Name = "Kapanis")]
    public TimeOnly? CloseTime { get; set; }

    [Display(Name = "Kapali")]
    public bool IsClosed { get; set; }
}
