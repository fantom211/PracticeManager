using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Json;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Student practice documents, versions and review.</summary>
public sealed class DocumentsController : StaffControllerBase
{
    private readonly IDocumentService _service;

    public DocumentsController(IDocumentService service) => _service = service;

    /// <summary>Lists documents.</summary>
    [HttpGet("api/v1/documents")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await _service.ListAsync(GetPaging(), GetFilters(), cancellationToken));

    /// <summary>Lists documents of one participant.</summary>
    [HttpGet("api/v1/participants/{id:guid}/documents")]
    public async Task<IActionResult> ParticipantDocuments(Guid id, CancellationToken cancellationToken)
    {
        var filters = GetFilters();
        filters["participantId"] = id.ToString("D");
        return Ok(await _service.ListAsync(GetPaging(), filters, cancellationToken));
    }

    /// <summary>Gets document detail with allowed actions.</summary>
    [HttpGet("api/v1/documents/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>Lists immutable document versions.</summary>
    [HttpGet("api/v1/documents/{id:guid}/versions")]
    public async Task<IActionResult> ListVersions(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.ListVersionsAsync(id, GetPaging(), cancellationToken));

    /// <summary>Downloads a document version.</summary>
    [HttpGet("api/v1/documents/{id:guid}/versions/{versionId:guid}/download")]
    public async Task<IActionResult> DownloadVersion(Guid id, Guid versionId, CancellationToken cancellationToken)
        => Download(await _service.DownloadVersionAsync(id, versionId, cancellationToken));

    /// <summary>Uploads a corrected staff version.</summary>
    [HttpPost("api/v1/documents/{id:guid}/versions")]
    [EnableRateLimiting("upload")]
    public async Task<IActionResult> UploadVersion(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null) throw Errors.BadRequest("Файл не загружен");
        return StatusCode(StatusCodes.Status201Created,
            await _service.UploadVersionAsync(id, await ReadAsync(file), file.FileName, file.ContentType, cancellationToken));
    }

    /// <summary>Accepts or returns a document with a comment.</summary>
    [HttpPost("api/v1/documents/{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
    {
        int? expectedVersion = null;
        if (body.TryGetProperty("versionNumber", out var version))
        {
            if (!version.TryGetInt32(out var number) || number < 1) throw Errors.BadRequest("Укажите положительный номер версии");
            expectedVersion = number;
        }
        return Ok(await _service.ReviewAsync(id, JsonMapper.String(body, "decision"), OptionalString(body, "comment"), cancellationToken, expectedVersion));
    }

    /// <summary>Lists review history.</summary>
    [HttpGet("api/v1/documents/{id:guid}/reviews")]
    public async Task<IActionResult> Reviews(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.ListReviewsAsync(id, GetPaging(), cancellationToken));

    /// <summary>Returns document completeness by practice and practice type.</summary>
    [HttpGet("api/v1/documents/completeness")]
    public async Task<IActionResult> Completeness([FromQuery] Guid? practiceId, CancellationToken cancellationToken)
        => Ok(await _service.GetCompletenessAsync(practiceId, cancellationToken));

    /// <summary>Lists participants with missing required documents.</summary>
    [HttpGet("api/v1/documents/missing")]
    public async Task<IActionResult> Missing(CancellationToken cancellationToken)
        => Ok(await _service.GetMissingAsync(GetPaging(), cancellationToken));

    private static string? OptionalString(JsonElement body, string name)
        => body.ValueKind == JsonValueKind.Object && body.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;
}
