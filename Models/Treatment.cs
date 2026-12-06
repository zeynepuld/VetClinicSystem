// klinikte yapilan islem, hizmetin adi. suresi ve ucretiyle birlikte tutulur. orn: Kuduz asisi, 15dk, 400TL
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetClinicSystem.Models;

public class Treatment
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(5, 480)]
    public int DurationMinutes { get; set; }

    [Precision(10, 2)]
    public decimal Price { get; set; }

    public ICollection<Vet> Vets { get; set; } = new List<Vet>();
}