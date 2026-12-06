// evcil hayvanin turu tutulur, kedi kopek kus vb
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

// turler icin enum kullanildi listeden secilecek. veritabaninda sayiyla tutulacak (Dog = 0, Cat = 1) olarak
public enum PetType
{
    [Display(Name = "Kopek")] Dog,
    [Display(Name = "Kedi")] Cat,
    [Display(Name = "Kus")] Bird,
    [Display(Name = "Tavsan")] Rabbit,
    [Display(Name = "Balik")] Fish,
    [Display(Name = "Inek")] Cow,
    [Display(Name = "Diger")] Other
}