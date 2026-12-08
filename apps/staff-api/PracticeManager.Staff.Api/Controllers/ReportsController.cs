using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>JSON reports and streamed XLSX exports.</summary>
public sealed class ReportsController : StaffControllerBase
{
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
        { "practices", "students", "documents", "organizations", "summary" };

    private readonly IReportService _service;

    public ReportsController(IReportService service) => _service = service;

    /// <summary>Returns report rows as JSON.</summary>
    [HttpGet("api/v1/reports/{report}")]
    public async Task<IActionResult> Get(string report, CancellationToken cancellationToken)
    {
        RequireReport(report);
        return Ok(await _service.GetAsync(report.ToLowerInvariant(), GetFilters(), cancellationToken));
    }

    /// <summary>Streams the same rows as an XLSX workbook.</summary>
    [HttpGet("api/v1/reports/{report}/export")]
    public async Task<IActionResult> Export(string report, CancellationToken cancellationToken)
    {
        RequireReport(report);
        var result = await _service.ExportAsync(report.ToLowerInvariant(), GetFilters(), cancellationToken);
        Response.ContentLength = result.Content.Length;
        return File(result.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.FileName);
    }

    private static void RequireReport(string report)
    {
        if (!Allowed.Contains(report)) throw Errors.NotFound("Отчёт не найден");
    }
}
