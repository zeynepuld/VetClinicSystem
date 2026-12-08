// evcil hayvanin ozellikleri tutulur: adi, turu, irki, dogum tarihi, kilosu, sahibi
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetClinicSystem.Models;

public class Pet
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    public PetType PetType { get; set; }

    [StringLength(50)]
    public string? Breed { get; set; }

    public DateOnly BirthDate { get; set; }

    [Precision(5, 2)]
    public decimal WeightKg { get; set; }

    [StringLength(260)]
    public string? PhotoPath { get; set; }

    // identitydeki AppUser hesabina baglanilacak
    [Required]
    
    public string OwnerId { get; set; } = string.Empty; // foreign key (evcil hayvanin sahibinin idsi)
    public AppUser Owner { get; set; } = null!; // navigation property (evcil hayvanin sahibinin kendisi yani FullName)

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}