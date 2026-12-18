// AI Asistan sayfasi: giris yapmis kullanici kendi MCP token'ini alir, yapay zeka asistanini baglama adimlarini
// gorur ve sitedeki sohbet asistaniyla (Gemini) konusur. her rol kullanabilir
//   GET  /Assistant        -> sayfa (sohbet, altta gelistirici bolumu: MCP adresi, Token olustur butonu)
//   POST /Assistant/Token  -> giris yapan kullanici icin token uretir ve ayni sayfada gosterir
//   POST /Assistant/Chat   -> sohbet: Gemini cevabi + kullanilan MCP araclari (JSON)
// token, POST api/auth/token ile ayni bicimde ve ayni surede (1 saat) uretilir, /mcp'de gecerlidir.
// fark: sifre sorulmaz, cunku kullanici zaten cookie ile giris yapmistir
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AssistantController : Controller
{
    // sohbet istegi sinirlari (asilirsa 400)
    private const int MaxMessages = 20;
    private const int MaxMessageLength = 1000;

    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions;
    private readonly IGeminiChatService _chatService;
    private readonly ILogger<AssistantController> _logger;

    public AssistantController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
        IOptionsMonitor<BearerTokenOptions> bearerTokenOptions, IGeminiChatService chatService,
        ILogger<AssistantController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _bearerTokenOptions = bearerTokenOptions;
        _chatService = chatService;
        _logger = logger;
    }

    // GET: /Assistant
    public IActionResult Index()
    {
        return View(CreateModel());
    }

    // POST: /Assistant/Token
    // token TempData'ya veya cookie'ye yazilmaz, sadece bu cevabin sayfasinda gorunur.
    // NoStore: tarayici token'li sayfayi onbellege almaz (geri tusu veya gecmisten tekrar gorunmez)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Token()
    {
        var token = await CreateBearerTokenAsync();
        if (token == null)
        {
            // hesap silinmis ama cookie hala gecerli olabilir: tekrar giris istenir
            return Challenge();
        }

        var model = CreateModel();
        model.Token = token.Value.Token;
        model.ExpiresAt = token.Value.ExpiresUtc.LocalDateTime;

        return View(nameof(Index), model);
    }

    // POST: /Assistant/Chat   govde: { "messages": [ { "role": "user", "text": "..." } ] }
    // cevap: { "reply": "...", "toolsUsed": [...] }, hata: { "error": "..." }
    // antiforgery token "RequestVerificationToken" basliginda gelir (sayfadaki JavaScript gonderir)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Chat([FromBody] ChatRequest? request)
    {
        // 1) istek kontrolu: en fazla 20 mesaj, her biri 1-1000 karakter, rol user/model, son mesaj kullanicidan
        var error = ValidateChatRequest(request);
        if (error != null)
        {
            return BadRequest(new { error });
        }

        // 2) API anahtari yoksa (user-secrets'ta Gemini:ApiKey) sohbet kapali
        if (!_chatService.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "AI asistan henuz yapilandirilmamis." });
        }

        // 3) giris yapan kullanici icin token: asistan MCP'ye bu kullanici olarak baglanir (onun yetkileriyle)
        var token = await CreateBearerTokenAsync();
        if (token == null)
        {
            return Unauthorized(new { error = "Oturumunuz gecersiz. Lutfen tekrar giris yapin." });
        }

        // 4) Gemini + MCP. hata ayrintisi loglanir, kullaniciya genel mesaj gider (anahtar ve token yazilmaz)
        try
        {
            var response = await _chatService.ChatAsync(request!.Messages, McpUrl(), token.Value.Token,
                HttpContext.RequestAborted);
            return Json(response);
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            // kullanici sayfadan ayrildi: cevap gonderilmez
            return new EmptyResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI asistan istegi basarisiz (kullanici {UserId})", _userManager.GetUserId(User));
            return StatusCode(StatusCodes.Status502BadGateway,
                new { error = "AI asistan su an cevap veremiyor. Lutfen biraz sonra tekrar deneyin." });
        }
    }

    // sohbet isteginin kurallari. sorun yoksa null, varsa kullaniciya gosterilecek mesaj
    private static string? ValidateChatRequest(ChatRequest? request)
    {
        if (request == null || request.Messages.Count == 0)
        {
            return "Mesaj bulunamadi.";
        }
        if (request.Messages.Count > MaxMessages)
        {
            return $"Sohbet en fazla {MaxMessages} mesaj olabilir. Yeni bir sohbet baslatin.";
        }
        foreach (var message in request.Messages)
        {
            if (message.Role != "user" && message.Role != "model")
            {
                return "Gecersiz mesaj rolu.";
            }
            if (string.IsNullOrWhiteSpace(message.Text) || message.Text.Length > MaxMessageLength)
            {
                return $"Her mesaj 1 ile {MaxMessageLength} karakter arasinda olmalidir.";
            }
        }
        if (request.Messages[^1].Role != "user")
        {
            return "Son mesaj kullanicidan olmalidir.";
        }
        return null;
    }

    // giris yapan kullanici icin bearer token (Token sayfasi ve sohbet ortak kullanir). kullanici yoksa null
    private async Task<(string Token, DateTimeOffset ExpiresUtc)?> CreateBearerTokenAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return null;
        }

        // sifreli girisle ayni kimlik ve roller (Identity'nin kendi olusturucusu)
        var principal = await _signInManager.CreateUserPrincipalAsync(user);

        // Program.cs'teki bearer semasinin ayarlari: ayni sifreleyici ve ayni sure (varsayilan 1 saat)
        var options = _bearerTokenOptions.Get(IdentityConstants.BearerScheme);
        var expiresUtc = DateTimeOffset.UtcNow.Add(options.BearerTokenExpiration);

        // bearer semasinin kendi urettigi token ile ayni icerik: kimlik + bitis zamani
        var ticket = new AuthenticationTicket(
            principal,
            new AuthenticationProperties { ExpiresUtc = expiresUtc },
            $"{IdentityConstants.BearerScheme}:AccessToken");

        return (options.BearerTokenProtector.Protect(ticket), expiresUtc);
    }

    // sayfanin acildigi adresten MCP adresi (http veya https, port ve varsa uygulama yolu dahil)
    private string McpUrl()
    {
        return $"{Request.Scheme}://{Request.Host}{Request.PathBase}/mcp";
    }

    private AssistantViewModel CreateModel()
    {
        return new AssistantViewModel
        {
            McpUrl = McpUrl(),
            ChatConfigured = _chatService.IsConfigured
        };
    }
}
