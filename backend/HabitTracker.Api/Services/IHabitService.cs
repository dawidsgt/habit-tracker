using HabitTracker.Api.Dtos;

namespace HabitTracker.Api.Services;

public interface IHabitService
{
    Task<IEnumerable<HabitReadDto>> GetAllAsync(bool includeArchived);
    Task<HabitReadDto?> GetAsync(int id);
    Task<HabitReadDto> CreateAsync(HabitCreateDto dto);
    Task<HabitReadDto?> UpdateAsync(int id, HabitUpdateDto dto);
    Task<bool> DeleteAsync(int id);

    Task<HabitLogReadDto?> LogAsync(int habitId, HabitLogCreateDto dto);
    Task<IEnumerable<HabitLogReadDto>> GetLogsAsync(int habitId);
    Task<HabitSummaryDto?> GetSummaryAsync(int habitId);
}
