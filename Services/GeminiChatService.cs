// IGeminiChatService'in uygulamasi: Gemini REST API (generateContent) + MCP istemcisi
// bir istegin akisi:
//   1. kendi MCP sunucumuza (/mcp) kullanicinin token'iyla baglan
//   2. araclari listele (ListTools) ve Gemini'nin anlayacagi bicime cevir (functionDeclarations)
//   3. mesajlari Gemini'ye gonder
//   4. Gemini arac isterse (functionCall) araci MCP'de cagir, sonucu (functionResponse) ekle, tekrar gonder
//   5. Gemini yazi ile cevap verince cevabi ve kullanilan araclarin adlarini dondur
// API anahtari sadece user-secrets'ta (Gemini:ApiKey), model adi appsettings.json'da (Gemini:Model)
// anahtar ve token hicbir cevaba ve loga yazilmaz
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class GeminiChatService : IGeminiChatService
{
    // bir soruda en fazla bu kadar arac turu (sonsuz donguye karsi). sinira gelinirse model araclarsiz
    // son bir cevap yazar (hata donmez)
    private const int MaxToolRounds = 8;

    // Gemini gecici hata verirse (503 yogunluk, 429 dakika kotasi, zaman asimi) bu kadar bekleyip bir kez daha denenir
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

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

        for (var round = 0; round < MaxToolRounds; round++)
        {
            var modelContent = await GenerateContentAsync(contents, functionDeclarations, allowTools: true, cancellationToken);
            var functionCalls = (modelContent["parts"]?.AsArray() ?? new JsonArray())
                .Select(part => part?["functionCall"])
                .Where(call => call != null)
                .ToList();

            // 5. arac istemediyse: cevap metni ve kullanilan araclar
            if (functionCalls.Count == 0)
            {
                return Answer(modelContent, toolsUsed);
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

        // tur siniri doldu: model elindeki arac sonuclariyla son bir cevap yazar, bu istekte arac cagiramaz
        _logger.LogWarning("Gemini {MaxRounds} arac turunda bitiremedi, aracsiz son cevap isteniyor", MaxToolRounds);
        var finalContent = await GenerateContentAsync(contents, functionDeclarations, allowTools: false, cancellationToken);
        return Answer(finalContent, toolsUsed);
    }

    // modelin cevabindaki yazilar birlestirilir (dusunce parcalari haric)
    private static ChatResponse Answer(JsonObject modelContent, List<string> toolsUsed)
    {
        var reply = string.Concat((modelContent["parts"]?.AsArray() ?? new JsonArray())
            .Where(part => part?["text"] != null && part["thought"]?.GetValue<bool>() != true)
            .Select(part => part!["text"]!.GetValue<string>()));

        return new ChatResponse
        {
            Reply = string.IsNullOrWhiteSpace(reply) ? "Bu soruya bir cevap uretemedim." : reply.Trim(),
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
    // allowTools false: model bu istekte arac cagiramaz, sadece yazi ile cevap verir (tur siniri dolunca)
    private async Task<JsonObject> GenerateContentAsync(JsonArray contents, JsonArray functionDeclarations,
        bool allowTools, CancellationToken cancellationToken)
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
        if (!allowTools)
        {
            // araclar tanimli kalir (gecmisteki arac cagrilari icin gerekli) ama yeni cagri yasaktir
            body["toolConfig"] = new JsonObject
            {
                ["functionCallingConfig"] = new JsonObject { ["mode"] = "NONE" }
            };
        }
        var bodyText = body.ToJsonString();

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(_model)}:generateContent";

        // en fazla 2 deneme: ilk denemede gecici hata (503, 429, zaman asimi) olursa kisa bir bekleme ve tekrar
        for (var attempt = 1; ; attempt++)
        {
            var lastAttempt = attempt == 2;

            // bir HttpRequestMessage iki kez gonderilemez: her denemede yenisi
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(bodyText, Encoding.UTF8, "application/json")
            };
            request.Headers.Add("x-goog-api-key", _apiKey);

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, cancellationToken);
            }
            catch (TaskCanceledException) when (!lastAttempt && !cancellationToken.IsCancellationRequested)
            {
                // HttpClient zaman asimi (kullanici sayfayi kapatmadi): bir kez daha dene
                _logger.LogWarning("Gemini zaman asimi, tekrar deneniyor");
                await Task.Delay(RetryDelay, cancellationToken);
                continue;
            }

            using (response)
            {
                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                var temporary = response.StatusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.TooManyRequests;
                if (temporary && !lastAttempt)
                {
                    _logger.LogWarning("Gemini gecici hata {StatusCode}, tekrar deneniyor", (int)response.StatusCode);
                    await Task.Delay(RetryDelay, cancellationToken);
                    continue;
                }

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
        }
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
            // kim oldugunu bilmek: sohbet gecmisinde arac sonuclari yok, bu yuzden whoami her istekte bir kez cagrilir
            "Cevap vermeden once whoami aracini cagirip kullanicinin adini ve rolunu ogren, sonra role gore konus: " +
            "Veterinarian ve Admin klinikteki tum hayvanlari gorur, onlara 'klinikteki hayvanlar' de; " +
            "Member sadece kendi hayvanlarini gorur, ona 'hayvaniniz' veya 'hayvanlariniz' de. " +
            // araclarin yapamadigi isler: sohbetten yapilamaz, dogru sayfa ve dugme soylenir
            "Hicbir aracin yapamadigi bir istek gelirse (ornegin asi eklemek, hayvan eklemek, randevuyu onaylamak) " +
            "bunun sohbetten yapilamayacagini soyle ve kullanicinin rolune uygun sayfayi goster: " +
            "asi ekleme sadece Veterinarian ve Admin yapar: Veterinarian icin 'Hayvanlar > hayvanin satirinda Detay > Yeni Asi', " +
            "Admin icin 'Yonetim > Hayvanlar > Detay > Yeni Asi'; Member asi ekleyemez, asi kaydini veteriner girer. " +
            "Hayvan ekleme: Member 'Hayvanlarim > Yeni Hayvan', Admin 'Yonetim > Hayvanlar > Yeni Hayvan'. " +
            "Hayvan bilgisini duzenleme: Member 'Hayvanlarim > Duzenle'. " +
            "Randevu tarihini degistirme: Member 'Randevularim > Duzenle'. " +
            "Randevuyu onaylama, reddetme veya tamamlama: Veterinarian 'Randevularim > Detay > Onayla / Reddet / Tamamla'. " +
            "Islem, veteriner ve klinik ayarlari: Admin 'Yonetim > Islemler / Veterinerler / Klinik Ayarlari'. " +
            "Kullanicinin rolu bir isi hic yapamiyorsa bunu acikca soyle. " +
            // hiz ve kota: her tur ayri bir Gemini istegi. birbirinden bagimsiz araclar ayni turda istenir
            "Birbirinden bagimsiz araclari (ornegin whoami, list_my_pets, list_treatments, list_vets) tek tek degil " +
            "ayni anda, tek turda cagir. " +
            // randevu alma: once ozet ve onay, arac sadece "evet"ten sonra
            "Randevu alma: hayvani, islemi ve veterineri araclarla bul. Kullanici veteriner soylemediyse o islemi yapan " +
            "veterinerleri adlariyla say ve hangisini istedigini sor. create_appointment cagirmadan once tek mesajda ozetle: " +
            "hayvan, islem, veteriner, tarih (gun adiyla) ve saat; sonra 'Onayliyor musunuz? (evet / hayir)' diye sor. " +
            "create_appointment'i sadece kullanicinin son mesaji 'evet' veya acik bir onay ise cagir; aksi halde cagirma. " +
            // sohbet gecmisinde sadece yazilar var, onceki arac sonuclari (id'ler) yok: id tahmin edilmez, tekrar bulunur
            "Id numaralarini asla tahmin etme ve onceki mesajlardan hatirlamaya calisma: create_appointment'tan hemen once " +
            "ayni istekte list_my_pets, list_treatments ve list_vets'i birlikte cagir ve ozetteki hayvan, islem ve " +
            "veteriner adlarinin id'lerini bunlardan al. Id'ler ozetteki adlarla birebir ayni kayitlara ait olmali. " +
            "Randevu olusunca durumunun Bekliyor oldugunu, veterinerin onaylayacagini soyle. " +
            "cancel_appointment icin de once iptal edilecek randevuyu ozetle ve ayni sekilde onay iste. " +
            "Bir arac hata donerse sebebini kullaniciya sade bir dille acikla ve ne yapabilecegini soyle. " +
            // cevap bicimi
            "Kullaniciya asla arac adi yazma (whoami, list_my_pets, create_appointment gibi); sadece sonucu anlat. " +
            "Randevu durumlarini Turkce yaz: Pending = Bekliyor, Approved = Onaylandi, Rejected = Reddedildi, " +
            "Completed = Tamamlandi, Cancelled = Iptal edildi. " +
            "Cevaplarin acik ve belirli olsun: tarih, saat, ad ve ucret gibi bilgileri tam yaz, 'veya', 'olabilir' gibi " +
            "belirsiz ifadeler kullanma. Id numaralarini kullaniciya yazma. " +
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
