using HabitTracker.Api.Data;
using HabitTracker.Api.Dtos;
using HabitTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Api.Services;

public class HabitService : IHabitService
{
    private readonly AppDbContext _db;

    public HabitService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<HabitReadDto>> GetAllAsync(bool includeArchived)
    {
        var q = _db.Habits.AsQueryable();
        if (!includeArchived) q = q.Where(h => !h.IsArchived);
        var items = await q.OrderBy(h => h.Name).ToListAsync();
        return items.Select(ToReadDto);
    }

    public async Task<HabitReadDto?> GetAsync(int id)
    {
        var h = await _db.Habits.FindAsync(id);
        return h is null ? null : ToReadDto(h);
    }

    public async Task<HabitReadDto> CreateAsync(HabitCreateDto dto)
    {
        var h = new Habit
        {
            Name = dto.Name,
            Category = dto.Category,
            Frequency = dto.Frequency,
            CustomDays = dto.CustomDays,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Habits.Add(h);
        await _db.SaveChangesAsync();
        return ToReadDto(h);
    }

    public async Task<HabitReadDto?> UpdateAsync(int id, HabitUpdateDto dto)
    {
        var h = await _db.Habits.FindAsync(id);
        if (h is null) return null;
        h.Name = dto.Name;
        h.Category = dto.Category;
        h.Frequency = dto.Frequency;
        h.CustomDays = dto.CustomDays;
        h.Notes = dto.Notes;
        h.IsArchived = dto.IsArchived;
        await _db.SaveChangesAsync();
        return ToReadDto(h);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var h = await _db.Habits.FindAsync(id);
        if (h is null) return false;
        _db.Habits.Remove(h);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<HabitLogReadDto?> LogAsync(int habitId, HabitLogCreateDto dto)
    {
        var exists = await _db.Habits.AnyAsync(h => h.Id == habitId);
        if (!exists) return null;

        var existing = await _db.HabitLogs
            .FirstOrDefaultAsync(l => l.HabitId == habitId && l.Date == dto.Date);

        if (existing is not null)
        {
            existing.Status = dto.Status;
            existing.Note = dto.Note;
        }
        else
        {
            existing = new HabitLog
            {
                HabitId = habitId,
                Date = dto.Date,
                Status = dto.Status,
                Note = dto.Note,
            };
            _db.HabitLogs.Add(existing);
        }

        await _db.SaveChangesAsync();
        return ToReadDto(existing);
    }

    public async Task<IEnumerable<HabitLogReadDto>> GetLogsAsync(int habitId)
    {
        var logs = await _db.HabitLogs
            .Where(l => l.HabitId == habitId)
            .OrderByDescending(l => l.Date)
            .ToListAsync();
        return logs.Select(ToReadDto);
    }

    public async Task<HabitSummaryDto?> GetSummaryAsync(int habitId)
    {
        var habit = await _db.Habits.FindAsync(habitId);
        if (habit is null) return null;

        var logs = await _db.HabitLogs
            .Where(l => l.HabitId == habitId)
            .OrderByDescending(l => l.Date)
            .ToListAsync();

        var done = logs.Count(l => l.Status == "done");
        var skipped = logs.Count(l => l.Status == "skipped");

        // Simple streak: consecutive days ending today with status "done"
        var streak = 0;
        var cursor = DateOnly.FromDateTime(DateTime.UtcNow);
        var byDate = logs.ToDictionary(l => l.Date, l => l.Status);
        while (byDate.TryGetValue(cursor, out var status) && status == "done")
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return new HabitSummaryDto
        {
            HabitId = habit.Id,
            Name = habit.Name,
            CurrentStreak = streak,
            TotalDone = done,
            TotalSkipped = skipped,
        };
    }

    private static HabitReadDto ToReadDto(Habit h) => new()
    {
        Id = h.Id,
        Name = h.Name,
        Category = h.Category,
        Frequency = h.Frequency,
        CustomDays = h.CustomDays,
        Notes = h.Notes,
        CreatedAt = h.CreatedAt,
        IsArchived = h.IsArchived,
    };

    private static HabitLogReadDto ToReadDto(HabitLog l) => new()
    {
        Id = l.Id,
        HabitId = l.HabitId,
        Date = l.Date,
        Status = l.Status,
        Note = l.Note,
    };
}
