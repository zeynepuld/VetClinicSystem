// klinigin calisma saatleri. acilis ve kapanis saatleri seklinde
namespace VetClinicSystem.Models;

public class WorkingHour
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
    public bool IsClosed { get; set; }
}