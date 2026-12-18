// AI Asistan sohbeti (POST /Assistant/Chat) icin istek ve cevap siniflari
// sohbet gecmisi sunucuda saklanmaz: tarayici her istekte tum mesajlari gonderir
namespace VetClinicSystem.Models;

// tek mesaj. role: "user" (kullanici) veya "model" (asistan) - Gemini'nin kullandigi adlar
public class ChatMessage
{
    public string Role { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}

// istek govdesi: { "messages": [ { "role": "user", "text": "..." } ] }
public class ChatRequest
{
    public List<ChatMessage> Messages { get; set; } = new();
}

// cevap: { "reply": "...", "toolsUsed": ["list_my_pets"] }
// toolsUsed: bu cevap icin MCP uzerinden cagrilan araclar (arayuzde kucuk etiketler olarak gosterilir)
public class ChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public List<string> ToolsUsed { get; set; } = new();
}
