using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Json;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Contracts, generated files and practice directions.</summary>
public sealed class ContractsController : StaffControllerBase
{
    private readonly IContractService _service;

    public ContractsController(IContractService service) => _service = service;

    /// <summary>Lists contracts.</summary>
    [HttpGet("api/v1/contracts")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => Ok(await _service.ListAsync(GetPaging(), GetFilters(), cancellationToken));

    /// <summary>Creates a draft contract (admin only).</summary>
    [HttpPost("api/v1/contracts")]
    public async Task<IActionResult> Create([FromBody] JsonElement body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.CreateAsync(body, cancellationToken));

    /// <summary>Gets contract detail with premises and linked practices.</summary>
    [HttpGet("api/v1/contracts/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.GetAsync(id, cancellationToken));

    /// <summary>Updates a draft or on-approval contract.</summary>
    [HttpPatch("api/v1/contracts/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.UpdateAsync(id, body, cancellationToken));

    /// <summary>Deletes an unused draft contract.</summary>
    [HttpDelete("api/v1/contracts/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Transitions a contract status.</summary>
    [HttpPost("api/v1/contracts/{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.ChangeStatusAsync(id, JsonMapper.String(body, "status"), cancellationToken));

    /// <summary>Renders a new immutable DOCX version of the contract.</summary>
    [HttpPost("api/v1/contracts/{id:guid}/generate")]
    public async Task<IActionResult> Generate(Guid id, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.GenerateAsync(id, cancellationToken));

    /// <summary>Renders a direction for a participant.</summary>
    [HttpPost("api/v1/participants/{id:guid}/direction")]
    public async Task<IActionResult> GenerateDirection(Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JsonElement? body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.GenerateDirectionAsync(id, body, cancellationToken));

    /// <summary>Lists contract file versions.</summary>
    [HttpGet("api/v1/contracts/{id:guid}/files")]
    public async Task<IActionResult> ListFiles(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.ListFilesAsync(id, GetPaging(), cancellationToken));

    /// <summary>Downloads a contract file version.</summary>
    [HttpGet("api/v1/contracts/{id:guid}/files/{fileId:guid}/download")]
    public async Task<IActionResult> DownloadFile(Guid id, Guid fileId, CancellationToken cancellationToken)
        => Download(await _service.DownloadFileAsync(id, fileId, cancellationToken));

    /// <summary>Uploads a signed scan as a new file version.</summary>
    [HttpPost("api/v1/contracts/{id:guid}/files")]
    [EnableRateLimiting("upload")]
    public async Task<IActionResult> UploadFile(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null) throw Errors.BadRequest("Файл не загружен");
        var uploaded = await _service.UploadFileAsync(id, await ReadAsync(file), file.FileName, file.ContentType, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, uploaded);
    }

    /// <summary>Deletes an unsigned draft file, never the last version.</summary>
    [HttpDelete("api/v1/contracts/{id:guid}/files/{fileId:guid}")]
    public async Task<IActionResult> DeleteFile(Guid id, Guid fileId, CancellationToken cancellationToken)
    {
        await _service.DeleteFileAsync(id, fileId, cancellationToken);
        return NoContent();
    }

    /// <summary>Returns resolved document token values for debugging.</summary>
    [HttpGet("api/v1/contracts/{id:guid}/preview-values")]
    public async Task<IActionResult> PreviewValues(Guid id, CancellationToken cancellationToken)
        => Ok(await _service.GetPreviewValuesAsync(id, cancellationToken));

    /// <summary>Links practices to a contract.</summary>
    [HttpPost("api/v1/contracts/{id:guid}/practices")]
    public async Task<IActionResult> LinkPractices(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _service.LinkPracticesAsync(id, JsonMapper.GuidList(body, "practiceIds"), cancellationToken));

    /// <summary>Unlinks a practice from a contract.</summary>
    [HttpDelete("api/v1/contracts/{id:guid}/practices/{practiceId:guid}")]
    public async Task<IActionResult> UnlinkPractice(Guid id, Guid practiceId, CancellationToken cancellationToken)
    {
        await _service.UnlinkPracticeAsync(id, practiceId, cancellationToken);
        return NoContent();
    }

    /// <summary>Replaces the students attached to a contract.</summary>
    [HttpPut("api/v1/contracts/{id:guid}/participants")]
    public async Task<IActionResult> SetParticipants(Guid id, [FromBody] JsonElement body, CancellationToken cancellationToken)
        => Ok(await _service.SetParticipantsAsync(id, JsonMapper.GuidList(body, "participantIds"), cancellationToken));
}