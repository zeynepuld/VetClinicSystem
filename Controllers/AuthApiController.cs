// REST API: MCP sunucusu icin giris token'i (herkese acik)
//   POST api/auth/token  -> govde: { "email": "...", "password": "..." }
//                           basarili: 200 + { "tokenType": "Bearer", "accessToken": "...", "expiresIn": 3600, "refreshToken": "..." }
//                           e-posta veya sifre hataliysa 401, eksik veya gecersiz alan 400
// token Identity'nin hazir bearer semasiyla (IdentityConstants.BearerScheme) uretilir.
// kullanicinin Id'si ve rolleri token'in icindedir, MCP araclari kullaniciyi buradan tanir.
// site girisi (cookie, Account/Login) bu uctan etkilenmez
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthApiController : ControllerBase
{
    private readonly SignInManager<AppUser> _signInManager;

    public AuthApiController(SignInManager<AppUser> signInManager)
    {
        _signInManager = signInManager;
    }

    // POST: api/auth/token
    // govde giris formundaki LoginViewModel ile ayni (RememberMe kullanilmaz, token her zaman 1 saat)
    [HttpPost("token")]
    public async Task<IActionResult> Token(LoginViewModel model)
    {
        // bu istekte giris cookie yerine bearer semasiyla yapilir: cevaba cookie degil token yazilir
        // SignInManager her istek icin yeni olusturulur (Scoped), site girisini etkilemez
        _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, isPersistent: false, lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            return Problem(title: "E-posta veya sifre hatali.", statusCode: StatusCodes.Status401Unauthorized);
        }

        // token cevabi (JSON) bearer semasi tarafindan zaten yazildi, buradan ek bir sey yazilmaz
        return new EmptyResult();
    }
}
