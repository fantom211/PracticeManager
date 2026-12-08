using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Append-only audit log read endpoint (admin only in the service layer).</summary>
public sealed class AuditController : StaffControllerBase
{
    private readonly IAuditService _service;

    public AuditController(IAuditService service) => _service = service;

    /// <summary>Lists audit log entries.</summary>
    [HttpGet("api/v1/audit-logs")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await _service.ListAsync(GetPaging(), GetFilters(), cancellationToken));
}
