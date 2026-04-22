namespace HabitTracker.Api.Models;

public class HabitLog
{
    public int Id { get; set; }
    public int HabitId { get; set; }
    public DateOnly Date { get; set; }
    public string Status { get; set; } = "done"; // done | skipped
    public string? Note { get; set; }

    public Habit? Habit { get; set; }
}
