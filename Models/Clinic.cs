// klinigin bilgileri tutulur: ad, adres, telefon
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    public ICollection<WorkingHour> WorkingHours { get; set; } = new List<WorkingHour>();
}