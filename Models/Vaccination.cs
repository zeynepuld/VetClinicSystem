// hayvana yapilan asi ve sonraki dozlarin tarihleri tutulur.
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Vaccination
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Required, StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }   // tek dozluk asiysa bos kalacak
}