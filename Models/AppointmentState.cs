// randevu durumlari: bekliyor / onaylandi/ reddedildi/ tamamlandi/ iptal edildi
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public enum AppointmentState
{
    [Display(Name = "Bekliyor")] Pending,
    [Display(Name = "Onaylandi")] Approved,
    [Display(Name = "Reddedildi")] Rejected,
    [Display(Name = "Tamamlandi")] Completed,
    [Display(Name = "Iptal Edildi")] Cancelled
}