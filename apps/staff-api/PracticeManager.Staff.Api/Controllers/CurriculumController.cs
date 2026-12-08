using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Curriculum plans, rows and XLSX import.</summary>
public sealed class CurriculumController : StaffControllerBase
{
    private readonly ICurriculumService _service;

    public CurriculumController(ICurriculumService service) => _service = service;

    /// <summary>Lists curriculum plans.</summary>
    [HttpGet("api/v1/curriculum-plans")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await _service.ListAsync(GetPaging(), GetFilters(), cancellationToken));

    /// <summary>Creates an empty draft plan.</summary>
    [HttpPost("api/v1/curriculum-plans")]
    public async Task<IActionResult> Create([FromBody] JsonElement body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateAsync(body, cancellationToken));

    /// <summary>Gets a plan with practices and import summary.</summary>
    [HttpGet("api/v1/curriculum-plans/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>Updates plan header fields.</summary>
    [HttpPatch("api/v1/curriculum-plans/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.UpdateAsync(id, body, cancellationToken));

    /// <summary>Deletes a plan without linked real practices.</summary>
    [HttpDelete("api/v1/curriculum-plans/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Lists rows of a curriculum plan.</summary>
    [HttpGet("api/v1/curriculum-plans/{id:guid}/practices")]
    public async Task<IActionResult> ListRows(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.ListRowsAsync(id, GetPaging(), cancellationToken));

    /// <summary>Adds a row manually.</summary>
    [HttpPost("api/v1/curriculum-plans/{id:guid}/practices")]
    public async Task<IActionResult> AddRow(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.AddRowAsync(id, body, cancellationToken));

    /// <summary>Updates a curriculum row.</summary>
    [HttpPatch("api/v1/curriculum-plans/{id:guid}/practices/{rowId:guid}")]
    public async Task<IActionResult> UpdateRow(Guid id, Guid rowId, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.UpdateRowAsync(id, rowId, body, cancellationToken));

    /// <summary>Deletes a curriculum row.</summary>
    [HttpDelete("api/v1/curriculum-plans/{id:guid}/practices/{rowId:guid}")]
    public async Task<IActionResult> DeleteRow(Guid id, Guid rowId, CancellationToken cancellationToken)
    {
        await _service.DeleteRowAsync(id, rowId, cancellationToken);
        return NoContent();
    }

    /// <summary>Downloads the XLSX import template.</summary>
    [HttpGet("api/v1/curriculum-plans/import-template")]
    public async Task<IActionResult> ImportTemplate(CancellationToken cancellationToken)
    {
        var content = await _service.GetImportTemplateAsync(cancellationToken);
        Response.ContentLength = content.Length;
        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "curriculum-import.xlsx");
    }

    /// <summary>Parses an uploaded XLSX and returns a preview without applying it.</summary>
    [HttpPost("api/v1/curriculum-plans/import/preview")]
    [EnableRateLimiting("upload")]
    public async Task<IActionResult> Preview(IFormFile file, [FromForm] string? planId,
        [FromForm] string? specialtyId, [FromForm] string? admissionYear, [FromForm] string? academicYear,
        CancellationToken cancellationToken)
    {
        if (file is null) throw Errors.BadRequest("Файл не загружен");
        using var stream = new MemoryStream(await ReadAsync(file));
        var preview = await _service.PreviewAsync(stream, OptionalGuid(planId), file.FileName, OptionalGuid(specialtyId),
            OptionalInt(admissionYear), academicYear, cancellationToken);
        return Ok(preview);
    }

    /// <summary>Applies edited rows in one transaction and activates the plan.</summary>
    [HttpPost("api/v1/curriculum-plans/{id:guid}/import/confirm")]
    public async Task<IActionResult> Confirm(Guid id, [FromBody] IReadOnlyList<CurriculumImportRow> rows, CancellationToken cancellationToken)
        => Ok(await _service.ConfirmAsync(id, rows, cancellationToken));

    private static Guid? OptionalGuid(string? value)
        => Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;

    private static int? OptionalInt(string? value)
        => int.TryParse(value, out var number) ? number : null;
}
