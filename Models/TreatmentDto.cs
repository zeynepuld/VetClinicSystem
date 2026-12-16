// REST API'nin dondurdugu islem bilgisi (entity yerine). api/treatments uclarinda kullanilir
namespace VetClinicSystem.Models;

public class TreatmentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    // entity'den DTO'ya kopyalama (is kurali yok, sadece alan esleme)
    public static TreatmentDto From(Treatment treatment)
    {
        return new TreatmentDto
        {
            Id = treatment.Id,
            Name = treatment.Name,
            Description = treatment.Description,
            DurationMinutes = treatment.DurationMinutes,
            Price = treatment.Price
        };
    }
}
