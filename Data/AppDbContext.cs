using Microsoft.EntityFrameworkCore; // EF core paketindeki siniflar kullanilacak. DbContext sinifi buradan gelecek.

namespace VetClinicSystem.Data;

public class AppDbContext : DbContext // EF core'un DbContext sinifindan AppDbContext sinifi turetildi. DbContextten miras alacak bu sayede veritabaniyla konusma yetenegi edinmis oldu.
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
}