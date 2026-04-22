using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Api.Dtos;

public class HabitCreateDto
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Category { get; set; }

    [Required, RegularExpression("^(daily|weekly|custom)$",
        ErrorMessage = "Frequency must be one of: daily, weekly, custom")]
    public string Frequency { get; set; } = "daily";

    [StringLength(100)]
    public string? CustomDays { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public class HabitUpdateDto : HabitCreateDto
{
    public bool IsArchived { get; set; }
}

public class HabitReadDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string Frequency { get; set; } = "daily";
    public string? CustomDays { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsArchived { get; set; }
}
