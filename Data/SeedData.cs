using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;


namespace VetClinicSystem.Data;

// seed: uygulama acildiginda gerekli baslangic verilerini olusturur
// roller, admin hesabi, klinik bilgileri, ornek islemler, uzmanliklar ve bir ornek veteriner
// her bolum once "bu veri zaten var mi?" diye kontrol eder varsa tekrar eklemez
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<AppDbContext>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // roller
        string[] roles = { "Admin", "Veterinarian", "Member" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // admin hesabi
        const string adminEmail = "zeynep.uludag2@ogr.sakarya.edu.tr";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Admin",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }

        // klinik ve haftalik calisma saatleri (pazar kapali)
        if (!await context.Clinics.AnyAsync())
        {
            var clinic = new Clinic
            {
                Name = "Veteriner Klinigi",
                Address = "Serdivan, Sakarya",
                Phone = "0530 300 30 30"
            };

            foreach (var day in Enum.GetValues<DayOfWeek>())
            {
                clinic.WorkingHours.Add(new WorkingHour
                {
                    DayOfWeek = day,
                    OpenTime = new TimeOnly(9, 0),
                    CloseTime = new TimeOnly(18, 0),
                    IsClosed = day == DayOfWeek.Sunday
                });
            }

            context.Clinics.Add(clinic);
        }

        // ornek islemler
        if (!await context.Treatments.AnyAsync())
        {
            context.Treatments.AddRange(
                new Treatment { Name = "Genel Muayene", DurationMinutes = 30, Price = 550 },
                new Treatment { Name = "Asi", DurationMinutes = 45, Price = 990 },
                new Treatment { Name = "Kisirlastirma", DurationMinutes = 60, Price = 2000 },
                new Treatment { Name = "Dis Temizligi", DurationMinutes = 60, Price = 1000 },
                new Treatment { Name = "Tiras", DurationMinutes = 45, Price = 800 });
        }

        // ornek uzmanlik alanlari
        if (!await context.Professions.AnyAsync())
        {
            context.Professions.AddRange(
                new Profession { Name = "Kucuk Hayvanlar" },
                new Profession { Name = "Cerrahi" },
                new Profession { Name = "Dermatoloji" },
                new Profession { Name = "Ciftlik Hayvanlari" });
        }

        // buraya kadar eklenenleri veritabanina kaydet
        await context.SaveChangesAsync();

        // ornek veteriner test icin: giris hesabi + vet kaydi
        const string vetEmail = "vet@klinik.com";
        if (await userManager.FindByEmailAsync(vetEmail) == null)
        {
            var vetUser = new AppUser
            {
                UserName = vetEmail,
                Email = vetEmail,
                FullName = "Zeynep Yilmaz",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(vetUser, "vet");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(vetUser, "Veterinarian");

                var vet = new Vet
                {
                    FullName = vetUser.FullName,
                    Title = "Uzm. Vet. Hek.",
                    UserId = vetUser.Id,
                    Treatments = await context.Treatments.ToListAsync(),
                    Professions = await context.Professions
                        .Where(p => p.Name == "Kucuk Hayvanlar")
                        .ToListAsync()
                };

                // hafta ici 09:00-17:00 musait
                var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                       DayOfWeek.Thursday, DayOfWeek.Friday };
                foreach (var day in weekdays)
                {
                    vet.Availabilities.Add(new Availability
                    {
                        DayOfWeek = day,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(17, 0)
                    });
                }

                context.Vets.Add(vet);
                await context.SaveChangesAsync();
            }
        }
    }
}