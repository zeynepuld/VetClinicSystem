// IVetPhotoService'in uygulamasi. wwwroot klasorunun diskteki yeri IWebHostEnvironment'tan gelir
namespace VetClinicSystem.Services;

public class VetPhotoService : IVetPhotoService
{
    // kurallar tek yerde: ImageFileAttribute (form dogrulamasi) da bunlari kullanir
    public static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB

    // dosyalarin web adresi ve wwwroot icindeki klasoru
    private const string WebFolder = "/images/vets/";
    private readonly string _folder;

    public VetPhotoService(IWebHostEnvironment env)
    {
        _folder = Path.Combine(env.WebRootPath, "images", "vets");
    }

    public async Task<string?> ValidateAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return "Sadece jpg, png veya webp dosyasi yuklenebilir.";
        }

        if (file.Length == 0 || file.Length > MaxBytes)
        {
            return "Fotograf bos olamaz ve en fazla 2 MB olabilir.";
        }

        // uzanti degistirilmis dosyalara karsi: dosyanin ilk baytlari gercek bir resim imzasi tasimali
        var header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        }

        if (!IsImageHeader(header))
        {
            return "Dosya gecerli bir jpg, png veya webp resmi degil.";
        }
        return null;
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        Directory.CreateDirectory(_folder); // klasor yoksa olusturulur

        // ayni adli iki dosya cakismasin diye benzersiz ad (Guid); kullanicinin verdigi ad kullanilmaz
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";

        await using var stream = new FileStream(Path.Combine(_folder, fileName), FileMode.CreateNew);
        await file.CopyToAsync(stream);

        return WebFolder + fileName;
    }

    public void Delete(string? photoPath)
    {
        if (string.IsNullOrEmpty(photoPath))
        {
            return;
        }

        // Path.GetFileName sadece dosya adini alir: "../" gibi ifadelerle klasor disina cikilamaz
        var fullPath = Path.Combine(_folder, Path.GetFileName(photoPath));
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    // JPEG: FF D8 FF   PNG: 89 50 4E 47   WEBP: "RIFF" .... "WEBP"
    private static bool IsImageHeader(byte[] h)
    {
        var jpeg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
        var png = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
        var webp = h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
        return jpeg || png || webp;
    }
}
