using Microsoft.AspNetCore.Identity;
using VetClinicSystem.Models;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Services;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Controllers;

var builder = WebApplication.CreateBuilder(args);

// bu uygulamada controller ve viewlar olacak
builder.Services.AddControllersWithViews();
// uygulamada AppDbContext servisi olacak ve SQL Server kullanacak. baglanti dizesi DefaultConnectionadli ayardan alinacak. Deger user-secretstan gelecek.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// servisler: her istek icin bir ornek olusturulur (AppDbContext ile ayni omur)
builder.Services.AddScoped<ITreatmentService, TreatmentService>();
builder.Services.AddScoped<IVetService, VetService>();
builder.Services.AddScoped<IAvailabilityService, AvailabilityService>();
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IVetPhotoService, VetPhotoService>(); // veteriner fotograflari (wwwroot/images/vets)

// AI Asistan sohbeti (Gemini + kendi MCP sunucumuz). HttpClient'i IHttpClientFactory verir
// Gemini:ApiKey sadece user-secrets'ta, Gemini:Model appsettings.json'da
// zaman asimi tek bir Gemini istegi icin; asilirsa servis bir kez daha dener (en kotu durumda ~1 dakika)
builder.Services.AddHttpClient<IGeminiChatService, GeminiChatService>(client =>
    client.Timeout = TimeSpan.FromSeconds(30));

// model baglama hazir mesajlari ingilizce gelir ("The field X must be a number." gibi), turkce yapildi
builder.Services.Configure<MvcOptions>(options =>
{
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
        name => $"{name} gecerli bir sayi olmalidir.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (value, name) => $"'{value}' degeri {name} icin gecersiz.");
    // REST API query parametreleri (?state=foo, ?maxPrice=abc) icin: alan adi olmayan mesajlar
    options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(
        value => $"'{value}' degeri gecersiz.");
    options.ModelBindingMessageProvider.SetNonPropertyValueMustBeANumberAccessor(
        () => "Deger gecerli bir sayi olmalidir.");
});

// uyelik sistemi. kullanici sinifi AppUser, rol sinifi hazir IdentityRole
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    // sau sifresini kabul etmesi iicin sifre kurallari duzenlendi
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    options.User.RequireUniqueEmail = true; // eposta kontrolu. kullanilmissa baska hesap acilmasin.
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// MCP sunucusu icin ikinci giris yolu: Identity'nin hazir bearer token semasi (ek paket ve migration gerekmez)
// token POST api/auth/token ile alinir, "Authorization: Bearer <token>" basligiyla gonderilir, 1 saat gecerlidir
// varsayilan sema cookie olarak kalir: bu sema sadece acikca isteyen uclarda (/mcp) kullanilir, site girisi degismez
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

// MCP sunucusu (HTTP uzerinden, ModelContextProtocol.AspNetCore). araclar Controllers/VetClinicMcpTools.cs icinde
// durumsuz (stateless): her istek kendi basina islenir ve kendi token'iyla dogrulanir. araclar kullaniciyi
// o istegin HttpContext'inden okur (IHttpContextAccessor)
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .AddAuthorizationFilters()
    .WithTools<VetClinicMcpTools>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // REST API (/api ile baslayan istekler): login veya erisim engeli sayfasina yonlendirme yerine
    // giris yoksa 401, rol yetmiyorsa 403 doner. diger isteklerde hazir davranis (yonlendirme) aynen kalir
    var redirectToLogin = options.Events.OnRedirectToLogin;
    var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;

    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        return redirectToLogin(context);
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        return redirectToAccessDenied(context);
    };
});

var app = builder.Build();

// Uygulama baslarken baslangic verilerini olustur
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    
    app.UseHsts();
}

app.UseHttpsRedirection();

// kultur tr-TR'ye sabitlendi: sayilar 1.250,50 bicimiyle okunur ve yazilir (istemcideki dogrulama-tr.js ile ayni)
var trCulture = new[] { new CultureInfo("tr-TR") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("tr-TR"),
    SupportedCultures = trCulture,
    SupportedUICultures = trCulture
});

// MapStaticAssets (asagida) sadece derleme aninda var olan dosyalari sunar.
// uygulama calisirken yuklenen veteriner fotograflari (wwwroot/images/vets) icin UseStaticFiles gerekir
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: sadece bearer token ile girilir (cookie kabul edilmez). token yoksa veya gecersizse 401
app.MapMcp("/mcp")
    .RequireAuthorization(policy => policy
        .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
        .RequireAuthenticatedUser());

app.Run();
