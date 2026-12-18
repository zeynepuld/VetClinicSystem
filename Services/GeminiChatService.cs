// IGeminiChatService'in uygulamasi: Gemini REST API (generateContent) + MCP istemcisi
// bir istegin akisi:
//   1. kendi MCP sunucumuza (/mcp) kullanicinin token'iyla baglan
//   2. araclari listele (ListTools) ve Gemini'nin anlayacagi bicime cevir (functionDeclarations)
//   3. mesajlari Gemini'ye gonder
//   4. Gemini arac isterse (functionCall) araci MCP'de cagir, sonucu (functionResponse) ekle, tekrar gonder
//   5. Gemini yazi ile cevap verince cevabi ve kullanilan araclarin adlarini dondur
// API anahtari sadece user-secrets'ta (Gemini:ApiKey), model adi appsettings.json'da (Gemini:Model)
// anahtar ve token hicbir cevaba ve loga yazilmaz
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class GeminiChatService : IGeminiChatService
{
    // bir soruda en fazla bu kadar arac turu (sonsuz donguye karsi)
    private const int MaxToolRounds = 5;

    private readonly HttpClient _httpClient;
    private readonly ILogger<GeminiChatService> _logger;
    private readonly string? _apiKey;
    private readonly string _model;

    // HttpClient, Program.cs'teki AddHttpClient ile gelir (IHttpClientFactory yonetir)
    public GeminiChatService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiChatService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = configuration["Gemini:ApiKey"];
        _model = configuration["Gemini:Model"] ?? "gemini-flash-latest";
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    public async Task<ChatResponse> ChatAsync(IReadOnlyList<ChatMessage> messages, string mcpUrl, string bearerToken,
        CancellationToken cancellationToken)
    {
        // 1. MCP istemcisi: kendi /mcp adresimize, kullanicinin token'iyla (Authorization: Bearer)
        //    sunucu bu token'dan kullaniciyi ve rolunu okur; araclar sitedeki kurallarla calisir
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(mcpUrl),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {bearerToken}" }
        });
        await using var mcpClient = await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);

        // 2. araclar -> Gemini functionDeclarations. parametreler MCP'nin JSON semasiyla aynen verilir
        //    (rolu yetmeyen araclar, ornegin Veterinarian icin create_appointment, listede zaten gelmez)
        var tools = await mcpClient.ListToolsAsync(cancellationToken: cancellationToken);
        var functionDeclarations = new JsonArray();
        foreach (var tool in tools)
        {
            functionDeclarations.Add(new JsonObject
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description,
                ["parametersJsonSchema"] = JsonNode.Parse(tool.JsonSchema.GetRawText())
            });
        }

        // 3. sohbet gecmisi Gemini bicimine: { role, parts: [ { text } ] }
        var contents = new JsonArray();
        foreach (var message in messages)
        {
            contents.Add(new JsonObject
            {
                ["role"] = message.Role,
                ["parts"] = new JsonArray(new JsonObject { ["text"] = message.Text })
            });
        }

        var toolsUsed = new List<string>();

        for (var round = 0; round <= MaxToolRounds; round++)
        {
            var modelContent = await GenerateContentAsync(contents, functionDeclarations, cancellationToken);
            var parts = modelContent["parts"]?.AsArray() ?? new JsonArray();
            var functionCalls = parts
                .Select(part => part?["functionCall"])
                .Where(call => call != null)
                .ToList();

            // 5. arac istemediyse: cevap metni (dusunce parcalari haric) ve kullanilan araclar
            if (functionCalls.Count == 0)
            {
                var reply = string.Concat(parts
                    .Where(part => part?["text"] != null && part["thought"]?.GetValue<bool>() != true)
                    .Select(part => part!["text"]!.GetValue<string>()));

                return new ChatResponse
                {
                    Reply = string.IsNullOrWhiteSpace(reply) ? "Bu soruya bir cevap uretemedim." : reply.Trim(),
                    ToolsUsed = toolsUsed
                };
            }

            // tur siniri doldu ama model hala arac istiyor: araclar cagrilmaz
            if (round == MaxToolRounds)
            {
                break;
            }

            // 4a. modelin cevabi gecmise ALDIGI GIBI eklenir (thoughtSignature ve id alanlari korunur;
            //     Gemini sonraki istekte kendi dusunce imzasini geri bekler)
            contents.Add(modelContent.DeepClone());

            // 4b. istenen her arac MCP uzerinden cagrilir, sonuclari tek bir "user" mesajinda geri verilir
            var responseParts = new JsonArray();
            foreach (var call in functionCalls)
            {
                var name = call!["name"]!.GetValue<string>();
                toolsUsed.Add(name);

                var functionResponse = new JsonObject
                {
                    ["name"] = name,
                    ["response"] = await CallMcpToolAsync(mcpClient, name, call["args"] as JsonObject, cancellationToken)
                };
                // cagrinin id'si varsa cevaba da ayni id yazilir (hangi cevabin hangi cagriya ait oldugu)
                if (call["id"] != null)
                {
                    functionResponse["id"] = call["id"]!.DeepClone();
                }

                responseParts.Add(new JsonObject { ["functionResponse"] = functionResponse });
            }
            contents.Add(new JsonObject { ["role"] = "user", ["parts"] = responseParts });
        }

        _logger.LogWarning("Gemini {MaxRounds} arac turunda cevabi bitiremedi", MaxToolRounds);
        return new ChatResponse
        {
            Reply = "Bu soru icin cok fazla adim gerekti. Lutfen soruyu daha kisa ve net sorun.",
            ToolsUsed = toolsUsed
        };
    }

    // MCP araci cagirir. sonuc metni Gemini'ye { result: ... } veya hata ise { error: ... } olarak verilir
    // (yetki ve kural hatalari MCP'den isError ile gelir; model bunu kullaniciya kendisi aciklar)
    private static async Task<JsonObject> CallMcpToolAsync(McpClient mcpClient, string name, JsonObject? args,
        CancellationToken cancellationToken)
    {
        // Gemini'nin argumanlari (JSON) -> MCP istemcisinin bekledigi sozluk
        var arguments = new Dictionary<string, object?>();
        foreach (var (key, value) in args ?? new JsonObject())
        {
            arguments[key] = value?.Deserialize<JsonElement>();
        }

        var result = await mcpClient.CallToolAsync(name, arguments, cancellationToken: cancellationToken);
        var text = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(block => block.Text));

        return result.IsError == true
            ? new JsonObject { ["error"] = text }
            : new JsonObject { ["result"] = text };
    }

    // Gemini REST: POST .../models/{model}:generateContent, anahtar x-goog-api-key basliginda (adreste degil)
    // temperature, topP, topK gonderilmez (modelin varsayilanlari kullanilir). donen: candidates[0].content
    private async Task<JsonObject> GenerateContentAsync(JsonArray contents, JsonArray functionDeclarations,
        CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["systemInstruction"] = new JsonObject
            {
                ["parts"] = new JsonArray(new JsonObject { ["text"] = SystemInstruction() })
            },
            // DeepClone: bir JsonNode tek bir ust nesneye baglanabilir, gecmis her turda yeniden kullanilir
            ["contents"] = contents.DeepClone(),
            ["tools"] = new JsonArray(new JsonObject { ["functionDeclarations"] = functionDeclarations.DeepClone() })
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", _apiKey);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            // Google'in hata govdesi loglanir (anahtar icermez); kullaniciya genel mesaj gider (controller)
            _logger.LogError("Gemini hatasi {StatusCode}: {Body}", (int)response.StatusCode, Shorten(json));
            throw new HttpRequestException($"Gemini istegi basarisiz: {(int)response.StatusCode}");
        }

        var content = JsonNode.Parse(json)?["candidates"]?[0]?["content"] as JsonObject;
        if (content == null)
        {
            // ornegin guvenlik filtresi cevabi engellediyse candidates bos gelir
            _logger.LogWarning("Gemini cevabinda content yok: {Body}", Shorten(json));
            throw new HttpRequestException("Gemini cevabinda content yok.");
        }
        return content;
    }

    // asistanin kurallari (Turkce, Turkce karaktersiz). bugunun tarihi "yarin", "gelecek hafta" gibi sorular icin
    private static string SystemInstruction()
    {
        var today = DateTime.Today;
        return
            "Sen bu veteriner klinigi web sitesinin yapay zeka asistanisin. " +
            "Sadece klinik, klinigin hizmetleri ve veterinerleri ile kullanicinin kendi verileri " +
            "(hayvanlari, asilari, randevulari) hakkinda cevap ver; baska konulari kibarca reddet. " +
            "Bilgi uydurma ve tahmin etme: gereken bilgiyi her zaman araclarla al. " +
            "create_appointment veya cancel_appointment cagirmadan once ayrintilari (hayvan, islem, veteriner, " +
            "tarih, saat veya iptal edilecek randevu) ozetle ve kullanicidan onay iste; araci ancak kullanici " +
            "acikca evet dedikten sonra cagir. " +
            "Kisa ve net cevap ver. Turkce yaz ama Turkce karakter kullanma (s, c, g, i, o, u harflerini kullan). " +
            "Duz metin yaz, Markdown kullanma (yildiz, # yok); liste gerekirse her maddeyi yeni satirda '- ' ile yaz. " +
            $"Bugunun tarihi: {today:yyyy-MM-dd} ({DayNames.Get(today.DayOfWeek)}).";
    }

    // loglar sismesin diye uzun govdeler kisaltilir
    private static string Shorten(string text)
    {
        return text.Length <= 2000 ? text : text[..2000] + "...";
    }
}
