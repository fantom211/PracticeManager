using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Dashboard KPI cards for the academic office and teachers.</summary>
public sealed class DashboardController : StaffControllerBase
{
    private readonly IDashboardService _service;

    public DashboardController(IDashboardService service) => _service = service;

    /// <summary>Returns aggregate KPI cards.</summary>
    [HttpGet("api/v1/dashboard/summary")]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
        => Ok(await _service.SummaryAsync(cancellationToken));

    /// <summary>Returns current practices.</summary>
    [HttpGet("api/v1/dashboard/current-practices")]
    public async Task<IActionResult> CurrentPractices(CancellationToken cancellationToken)
        => Ok(await _service.CurrentPracticesAsync(cancellationToken));

    /// <summary>Returns the teacher cabinet summary.</summary>
    [HttpGet("api/v1/dashboard/teacher")]
    public async Task<IActionResult> Teacher(CancellationToken cancellationToken)
        => Ok(await _service.TeacherAsync(cancellationToken));

    /// <summary>Returns upcoming task and practice deadlines.</summary>
    [HttpGet("api/v1/dashboard/upcoming-deadlines")]
    public async Task<IActionResult> UpcomingDeadlines(CancellationToken cancellationToken)
        => Ok(await _service.UpcomingDeadlinesAsync(cancellationToken));
}
