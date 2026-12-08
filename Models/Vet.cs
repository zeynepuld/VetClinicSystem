// veterinerin bilgileri tutulur
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Vet
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Title { get; set; }   // Uzm. Vet. Hek.

    // identitydeki AppUser hesabina baglanilacak
    public string? UserId { get; set; } // foreign key (hesabin numarasi)
    public AppUser? User { get; set; } // navigation property (hesabin kendisi)

    public ICollection<Profession> Professions { get; set; } = new List<Profession>();
    public ICollection<Treatment> Treatments { get; set; } = new List<Treatment>();
    public ICollection<Availability> Availabilities { get; set; } = new List<Availability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}