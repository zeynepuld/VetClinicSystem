// MCP araclarinin dondurdugu evcil hayvan bilgisi (entity yerine). sahip bilgisi ve fotograf yolu verilmez
namespace VetClinicSystem.Models;

public class PetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // tur metin olarak: Dog, Cat, Bird, Rabbit, Fish, Cow, Other
    public string PetType { get; set; } = string.Empty;

    public string? Breed { get; set; }
    public DateOnly BirthDate { get; set; }
    public decimal WeightKg { get; set; }

    // entity'den DTO'ya kopyalama (is kurali yok, sadece alan esleme)
    public static PetDto From(Pet pet)
    {
        return new PetDto
        {
            Id = pet.Id,
            Name = pet.Name,
            PetType = pet.PetType.ToString(),
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg
        };
    }
}
