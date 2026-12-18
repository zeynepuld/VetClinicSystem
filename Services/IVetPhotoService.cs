// veteriner fotograflarinin kurallari ve dosya islemleri (wwwroot/images/vets klasoru)
namespace VetClinicSystem.Services;

public interface IVetPhotoService
{
    // dosya kurallara uyuyor mu? uyuyorsa null, uymuyorsa hata mesaji doner
    // (uzanti, boyut ve dosyanin ilk baytlarina bakarak gercekten resim olup olmadigi)
    Task<string?> ValidateAsync(IFormFile file);

    // dosyayi benzersiz bir adla kaydeder, web adresini doner: /images/vets/<guid>.jpg
    Task<string> SaveAsync(IFormFile file);

    // web adresi verilen dosyayi siler. null ise veya dosya yoksa bir sey yapmaz
    void Delete(string? photoPath);
}
