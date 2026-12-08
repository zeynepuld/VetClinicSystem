using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;

namespace VetClinicSystem.Data;

public class AppDbContext : IdentityDbContext<AppUser> // EF coreun DbContext sinifindan AppDbContext sinifi turetildi. DbContextten miras alacak bu sayede veritabaniyla konusma yetenegi edinmis oldu. // yeni: sinif tanimi Identity eklenince degistirildi
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Clinic> Clinics { get; set; }
    public DbSet<WorkingHour> WorkingHours { get; set; }
    public DbSet<Treatment> Treatments { get; set; }
    public DbSet<Profession> Professions { get; set; }
    public DbSet<Vet> Vets { get; set; }
    public DbSet<Availability> Availabilities { get; set; }
    public DbSet<Pet> Pets { get; set; }
    public DbSet<Vaccination> Vaccinations { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<ExamNote> ExamNotes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // randevusu olan hayvan, islem,veteriner silinirse eger
        // randevular otomatik silinmesin
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Pet).WithMany(p => p.Appointments)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Treatment).WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Vet).WithMany(v => v.Appointments)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Pet>()
            .HasOne(p => p.Owner).WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Vet>()
            .HasOne(v => v.User).WithOne()
            .HasForeignKey<Vet>(v => v.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}