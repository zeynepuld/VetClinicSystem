// REST API ile yeni randevu istegi (POST api/appointments)
// alan adlari AppointmentFormViewModel ile ayni: servisin dondurdugu hata alan adlari bunlarla eslesir
// ornek govde: { "petId": 1, "treatmentId": 2, "vetId": 1, "date": "2026-12-21", "time": "10:30" }
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class AppointmentCreateDto
{
    // nullable: alan gonderilmezse 0 yerine Required hatasi ciksin
    [Required(ErrorMessage = "Hayvan secin.")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Islem secin.")]
    public int? TreatmentId { get; set; }

    [Required(ErrorMessage = "Veteriner secin.")]
    public int? VetId { get; set; }

    // bicim: yyyy-MM-dd
    [Required(ErrorMessage = "Tarih zorunludur.")]
    public DateOnly? Date { get; set; }

    // bicim: HH:mm
    [Required(ErrorMessage = "Saat secin.")]
    public TimeOnly? Time { get; set; }
}
