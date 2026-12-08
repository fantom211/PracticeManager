using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Json;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Individual and group tasks.</summary>
public sealed class TasksController : StaffControllerBase
{
    private readonly ITaskService _service;

    public TasksController(ITaskService service) => _service = service;

    /// <summary>Lists tasks.</summary>
    [HttpGet("api/v1/tasks")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await _service.ListAsync(GetPaging(), GetFilters(), cancellationToken));

    /// <summary>Creates an individual task.</summary>
    [HttpPost("api/v1/tasks")]
    public async Task<IActionResult> Create([FromBody] JsonElement body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateAsync(body, cancellationToken));

    /// <summary>Creates one task for every participant of a practice.</summary>
    [HttpPost("api/v1/tasks/group")]
    public async Task<IActionResult> CreateGroup([FromBody] JsonElement body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateGroupAsync(body, cancellationToken));

    /// <summary>Gets task detail.</summary>
    [HttpGet("api/v1/tasks/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>Updates task title, description or deadline.</summary>
    [HttpPatch("api/v1/tasks/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.UpdateAsync(id, body, cancellationToken));

    /// <summary>Accepts or returns a task submission.</summary>
    [HttpPost("api/v1/tasks/{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.ReviewAsync(id, JsonMapper.String(body, "decision"), OptionalString(body, "comment"), cancellationToken));

    /// <summary>Deletes an assigned, unsubmitted task.</summary>
    [HttpDelete("api/v1/tasks/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    private static string? OptionalString(JsonElement body, string name)
        => body.ValueKind == JsonValueKind.Object && body.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;
}
