// veterinerlerin uzmanlik alanlari
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Profession
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Vet> Vets { get; set; } = new List<Vet>();
}