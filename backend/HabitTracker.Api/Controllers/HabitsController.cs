using HabitTracker.Api.Dtos;
using HabitTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Api.Controllers;

[ApiController]
[Route("api/habits")]
public class HabitsController : ControllerBase
{
    private readonly IHabitService _service;

    public HabitsController(IHabitService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<HabitReadDto>>> GetAll([FromQuery] bool includeArchived = false)
        => Ok(await _service.GetAllAsync(includeArchived));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HabitReadDto>> Get(int id)
    {
        var h = await _service.GetAsync(id);
        return h is null ? NotFound() : Ok(h);
    }

    [HttpPost]
    public async Task<ActionResult<HabitReadDto>> Create([FromBody] HabitCreateDto dto)
    {
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<HabitReadDto>> Update(int id, [FromBody] HabitUpdateDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
        => await _service.DeleteAsync(id) ? NoContent() : NotFound();

    [HttpPost("{id:int}/logs")]
    public async Task<ActionResult<HabitLogReadDto>> Log(int id, [FromBody] HabitLogCreateDto dto)
    {
        var log = await _service.LogAsync(id, dto);
        return log is null ? NotFound() : Ok(log);
    }

    [HttpGet("{id:int}/logs")]
    public async Task<ActionResult<IEnumerable<HabitLogReadDto>>> GetLogs(int id)
        => Ok(await _service.GetLogsAsync(id));

    [HttpGet("{id:int}/summary")]
    public async Task<ActionResult<HabitSummaryDto>> Summary(int id)
    {
        var s = await _service.GetSummaryAsync(id);
        return s is null ? NotFound() : Ok(s);
    }
}
