// yuklenen fotograf icin dogrulama: izinli uzanti (jpg, png, webp) ve en fazla 2 MB
// sunucuda IsValid calisir; istemcide AddValidation'in yazdigi data-val-* nitelikleri
// wwwroot/js/resim-dogrulama.js tarafindan okunur (sayfa gonderilmeden once uyari verilir)
// kurallar VetPhotoService'ten gelir, iki yerde ayri ayri yazilmaz
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetClinicSystem.Services;

namespace VetClinicSystem.Models;

public class ImageFileAttribute : ValidationAttribute, IClientModelValidator
{
    private const string TypeMessage = "Sadece jpg, png veya webp dosyasi yuklenebilir.";
    private const string SizeMessage = "Fotograf en fazla 2 MB olabilir.";

    // sunucu tarafi
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // dosya secilmediyse gecerli (fotograf zorunlu degil)
        if (value is not IFormFile file)
        {
            return ValidationResult.Success;
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!VetPhotoService.AllowedExtensions.Contains(extension))
        {
            return new ValidationResult(TypeMessage);
        }
        if (file.Length > VetPhotoService.MaxBytes)
        {
            return new ValidationResult(SizeMessage);
        }
        return ValidationResult.Success;
    }

    // istemci tarafi: <input type="file"> etiketine kurallar ve mesajlar yazilir
    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-resimturu"] = TypeMessage;
        context.Attributes["data-val-resimturu-uzantilar"] = string.Join(",", VetPhotoService.AllowedExtensions);
        context.Attributes["data-val-resimboyutu"] = SizeMessage;
        context.Attributes["data-val-resimboyutu-maxbayt"] = VetPhotoService.MaxBytes.ToString();
        // tarayici dosya secme penceresinde de sadece bu turler gosterilsin
        context.Attributes["accept"] = string.Join(",", VetPhotoService.AllowedExtensions);
    }
}
