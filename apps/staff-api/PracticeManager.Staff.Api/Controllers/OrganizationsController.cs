using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Abstractions;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Organizations and contract coverage.</summary>
public sealed class OrganizationsController : StaffControllerBase
{
    private readonly IOrganizationService _service;

    public OrganizationsController(IOrganizationService service) => _service = service;

    /// <summary>Lists organizations.</summary>
    [HttpGet("api/v1/organizations")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await _service.ListAsync(GetPaging(), GetFilters(), cancellationToken));

    /// <summary>Creates an organization (admin only).</summary>
    [HttpPost("api/v1/organizations")]
    public async Task<IActionResult> Create([FromBody] JsonElement body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateAsync(body, cancellationToken));

    /// <summary>Gets organization detail.</summary>
    [HttpGet("api/v1/organizations/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>Updates an organization (admin only).</summary>
    [HttpPatch("api/v1/organizations/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.UpdateAsync(id, body, cancellationToken));

    /// <summary>Deletes an unused organization (admin only).</summary>
    [HttpDelete("api/v1/organizations/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Lists organizations linked to practices but without an active contract.</summary>
    [HttpGet("api/v1/organizations/without-active-contract")]
    public async Task<IActionResult> WithoutActiveContract(CancellationToken cancellationToken)
        => Ok(await _service.WithoutActiveContractAsync(GetPaging(), cancellationToken));
}
