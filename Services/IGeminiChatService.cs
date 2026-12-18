// AI Asistan sohbeti: Gemini modeli + kendi MCP sunucumuz (/mcp)
// model veriye dogrudan erismez; her arac cagrisi MCP uzerinden, giris yapan kullanicinin token'iyla yapilir.
// boylece asistan kullanicinin sitede gorebildiginden fazlasini goremez
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface IGeminiChatService
{
    // Gemini:ApiKey ayari (user-secrets) var mi? yoksa sohbet kullanilamaz
    bool IsConfigured { get; }

    // mesaj gecmisine Gemini'nin cevabini uretir. model arac isterse arac MCP'de cagrilir (en fazla 5 tur)
    // mcpUrl: kendi MCP adresimiz, bearerToken: giris yapan kullanici icin uretilmis token
    // hata olursa (Gemini veya MCP) exception atar; ayrintilar loglanir
    Task<ChatResponse> ChatAsync(IReadOnlyList<ChatMessage> messages, string mcpUrl, string bearerToken,
        CancellationToken cancellationToken);
}
