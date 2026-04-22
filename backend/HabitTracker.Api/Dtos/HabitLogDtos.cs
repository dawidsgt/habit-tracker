using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Api.Dtos;

public class HabitLogCreateDto
{
    [Required]
    public DateOnly Date { get; set; }

    [Required, RegularExpression("^(done|skipped)$",
        ErrorMessage = "Status must be one of: done, skipped")]
    public string Status { get; set; } = "done";

    [StringLength(500)]
    public string? Note { get; set; }
}

public class HabitLogReadDto
{
    public int Id { get; set; }
    public int HabitId { get; set; }
    public DateOnly Date { get; set; }
    public string Status { get; set; } = "done";
    public string? Note { get; set; }
}

public class HabitSummaryDto
{
    public int HabitId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CurrentStreak { get; set; }
    public int TotalDone { get; set; }
    public int TotalSkipped { get; set; }
}
