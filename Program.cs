using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;

var builder = WebApplication.CreateBuilder(args);

// bu uygulamada controller ve viewlar olacak
builder.Services.AddControllersWithViews();
// uygulamada AppDbContext servisi olacak ve SQL Server kullanacak. baglanti dizesi DefaultConnectionadli ayardan alinacak. Deger user-secretstan gelecek.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
