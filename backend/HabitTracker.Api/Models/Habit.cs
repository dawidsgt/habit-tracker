namespace HabitTracker.Api.Models;

public class Habit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string Frequency { get; set; } = "daily"; // daily | weekly | custom
    public string? CustomDays { get; set; }          // e.g. "Mon,Wed,Fri"
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsArchived { get; set; }

    public List<HabitLog> Logs { get; set; } = new();
}
