// AI Asistan sayfasinin verileri: MCP adresi ve (butona basildiysa) kullanicinin token'i
namespace VetClinicSystem.Models;

public class AssistantViewModel
{
    // sayfanin acildigi adresten olusturulan tam MCP adresi (ornek: http://localhost:5081/mcp)
    public string McpUrl { get; set; } = string.Empty;

    // "Token olustur" butonundan sonra dolar. sadece o cevapta gosterilir, hicbir yerde saklanmaz
    public string? Token { get; set; }

    // token'in gecerliligini yitirecegi zaman (sunucunun yerel saati)
    public DateTime? ExpiresAt { get; set; }

    // Gemini:ApiKey ayarli mi? degilse sayfada sohbet yerine kisa bir bilgi kutusu gosterilir
    public bool ChatConfigured { get; set; }
}
