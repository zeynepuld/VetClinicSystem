// veterinerin haftada musait oldugu zamanlar tutulur: Sali 10.00-16.00 gibi
namespace VetClinicSystem.Models;

public class Availability
{
    public int Id { get; set; }

    public int VetId { get; set; }
    public Vet Vet { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}