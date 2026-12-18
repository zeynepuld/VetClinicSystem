// veterinerin bilgileri tutulur
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicSystem.Models;

public class Vet
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Title { get; set; }   // Uzm. Vet. Hek.

    // fotografin web adresi, orn: /images/vets/3f2a...c1.jpg (dosya wwwroot/images/vets icinde)
    [StringLength(260)]
    public string? PhotoPath { get; set; }

    // ana sayfadaki ekip kartinda gorunen kisa tanitim
    [StringLength(300)]
    public string? Bio { get; set; }

    // fotograf yoksa gosterilen bas harfler: "Zeynep Yilmaz" -> "ZY". veritabanina yazilmaz
    [NotMapped]
    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            var first = parts[0][0];
            var last = parts.Length > 1 ? parts[^1][0].ToString() : "";
            // ToUpperInvariant: tr-TR kulturunde "i" harfi "I" yerine noktali buyuk i olurdu
            return (first + last).ToUpperInvariant();
        }
    }

    // identitydeki AppUser hesabina baglanilacak
    public string? UserId { get; set; } // foreign key (hesabin numarasi)
    public AppUser? User { get; set; } // navigation property (hesabin kendisi)

    public ICollection<Profession> Professions { get; set; } = new List<Profession>();
    public ICollection<Treatment> Treatments { get; set; } = new List<Treatment>();
    public ICollection<Availability> Availabilities { get; set; } = new List<Availability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}