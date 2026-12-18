// AI Asistan sayfasi: giris yapmis kullanici kendi MCP token'ini alir ve yapay zeka asistanini baglama adimlarini gorur
//   GET  /Assistant        -> sayfa (MCP adresi, Token olustur butonu)
//   POST /Assistant/Token  -> giris yapan kullanici icin token uretir ve ayni sayfada gosterir
// sohbet botu yoktur, sadece baglanti bilgisi verilir. her rol kullanabilir
// token, POST api/auth/token ile ayni bicimde ve ayni surede (1 saat) uretilir, /mcp'de gecerlidir.
// fark: sifre sorulmaz, cunku kullanici zaten cookie ile giris yapmistir
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AssistantController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions;

    public AssistantController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
        IOptionsMonitor<BearerTokenOptions> bearerTokenOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _bearerTokenOptions = bearerTokenOptions;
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
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            // hesap silinmis ama cookie hala gecerli olabilir: tekrar giris istenir
            return Challenge();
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

        var model = CreateModel();
        model.Token = options.BearerTokenProtector.Protect(ticket);
        model.ExpiresAt = expiresUtc.LocalDateTime;

        return View(nameof(Index), model);
    }

    // sayfanin acildigi adresten MCP adresi (http veya https, port ve varsa uygulama yolu dahil)
    private AssistantViewModel CreateModel()
    {
        return new AssistantViewModel
        {
            McpUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/mcp"
        };
    }
}
