// REST API'nin dondurdugu veteriner bilgisi: ad, unvan ve yaptigi islemlerin adlari
// hesap bilgileri (e-posta, UserId) disari verilmez
namespace VetClinicSystem.Models;

public class VetDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Title { get; set; }

    // yaptigi islemlerin adlari, alfabetik
    public List<string> Treatments { get; set; } = new();

    // veteriner Treatments ile yuklenmis olmali
    public static VetDto From(Vet vet)
    {
        return new VetDto
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Title = vet.Title,
            Treatments = vet.Treatments
                .OrderBy(t => t.Name)
                .Select(t => t.Name)
                .ToList()
        };
    }
}
