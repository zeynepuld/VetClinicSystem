using Microsoft.AspNetCore.Identity;
using VetClinicSystem.Models;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// bu uygulamada controller ve viewlar olacak
builder.Services.AddControllersWithViews();
// uygulamada AppDbContext servisi olacak ve SQL Server kullanacak. baglanti dizesi DefaultConnectionadli ayardan alinacak. Deger user-secretstan gelecek.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// servisler: her istek icin bir ornek olusturulur (AppDbContext ile ayni omur)
builder.Services.AddScoped<ITreatmentService, TreatmentService>();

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

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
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
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
