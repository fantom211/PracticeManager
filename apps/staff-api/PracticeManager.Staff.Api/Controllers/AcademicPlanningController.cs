using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Services;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Stage planning and document requirements.</summary>
public sealed class AcademicPlanningController(AcademicPlanningService service) : StaffControllerBase
{
    [HttpGet("api/v1/practice-types/{id:guid}/document-requirements")]
    public async Task<IActionResult> Requirements(Guid id, CancellationToken ct) => Ok(await service.RequirementsAsync(id, ct));
    [HttpPut("api/v1/practice-types/{id:guid}/document-requirements")]
    public async Task<IActionResult> SetRequirements(Guid id, RequirementsInput input, CancellationToken ct) => Ok(await service.SetRequirementsAsync(id, input, ct));
    [HttpPut("api/v1/practices/{id:guid}/stages")]
    public async Task<IActionResult> Stages(Guid id, StagesInput input, CancellationToken ct) => Ok(await service.SetStagesAsync(id, input, ct));
}
