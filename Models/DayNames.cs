// gun adlarini ekranda turkce (turkce karaktersiz) gostermek icin yardimci sinif
namespace VetClinicSystem.Models;

public static class DayNames
{
    // ekranda kullanilan sira: haftaya pazartesiden baslanir
    public static readonly DayOfWeek[] Week =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Get(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Sali",
            DayOfWeek.Wednesday => "Carsamba",
            DayOfWeek.Thursday => "Persembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            _ => "Pazar"
        };
    }

    // pazartesi = 0 ... pazar = 6 (siralama icin)
    public static int Order(DayOfWeek day)
    {
        return ((int)day + 6) % 7;
    }
}
