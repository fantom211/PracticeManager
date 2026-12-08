using Microsoft.AspNetCore.Mvc;
using PracticeManager.Staff.Application.Services;

namespace PracticeManager.Staff.Api.Controllers;

/// <summary>Teacher workspace, assignments and document metadata.</summary>
public sealed class TeachingWorkspaceController(TeachingWorkspaceService service) : StaffControllerBase
{
    [HttpGet("api/v1/documents/{id:guid}/comments")]
    public async Task<IActionResult> Comments(Guid id, CancellationToken ct) => Ok(await service.CommentsAsync(id, ct));
    [HttpPost("api/v1/documents/{id:guid}/comments")]
    public async Task<IActionResult> Comment(Guid id, CommentInput input, CancellationToken ct) => StatusCode(201, await service.AddCommentAsync(id, input, ct));
    [HttpPatch("api/v1/documents/{id:guid}/deadline")]
    public async Task<IActionResult> Deadline(Guid id, DeadlineInput input, CancellationToken ct) => Ok(await service.DeadlineAsync(id, input.DueDate, ct));
    [HttpPatch("api/v1/documents/{id:guid}/print-status")]
    public async Task<IActionResult> Print(Guid id, PrintInput input, CancellationToken ct) => Ok(await service.PrintAsync(id, input.PrintStatus, ct));
    [HttpGet("api/v1/notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct) => Ok(await service.NotificationsAsync(ct));
    [HttpPost("api/v1/notifications/{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct) => Ok(await service.ReadNotificationsAsync(id, ct));
    [HttpPost("api/v1/notifications/read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct) => Ok(await service.ReadNotificationsAsync(null, ct));
    [HttpGet("api/v1/assignment-templates")]
    public async Task<IActionResult> Templates(Guid? practiceTypeId, Guid? curriculumPracticeId, CancellationToken ct) => Ok(await service.TemplatesAsync(practiceTypeId, curriculumPracticeId, ct));
    [HttpPost("api/v1/assignment-templates")]
    public async Task<IActionResult> CreateTemplate(AssignmentTemplateInput input, CancellationToken ct) => StatusCode(201, await service.CreateTemplateAsync(input, ct));
    [HttpGet("api/v1/participants/{id:guid}/assignment")]
    public async Task<IActionResult> Assignment(Guid id, CancellationToken ct) => Ok(await service.AssignmentAsync(id, ct));
    [HttpPost("api/v1/participants/{id:guid}/assignment")]
    public async Task<IActionResult> Assign(Guid id, AssignInput input, CancellationToken ct) => StatusCode(201, await service.AssignAsync(id, input.TemplateId, ct));
    [HttpPost("api/v1/participants/{id:guid}/assignment/report/review")]
    public async Task<IActionResult> ReviewReport(Guid id, ReportReviewInput input, CancellationToken ct) => Ok(await service.ReviewReportAsync(id, input, ct));
    [HttpPut("api/v1/participants/{id:guid}/progress")]
    public async Task<IActionResult> Progress(Guid id, ProgressInput input, CancellationToken ct) => Ok(await service.ProgressAsync(id, input, ct));
    [HttpPut("api/v1/participants/{id:guid}/placement")]
    public async Task<IActionResult> Placement(Guid id, PlacementInput input, CancellationToken ct) => Ok(await service.PlacementAsync(id, input, ct));
    [HttpPatch("api/v1/diary-entries/{id:guid}/review")]
    public async Task<IActionResult> DiaryReview(Guid id, DiaryReviewInput input, CancellationToken ct) => Ok(await service.DiaryReviewAsync(id, input.SupervisorMark, ct));
    [HttpPatch("api/v1/tasks/{id:guid}/status")]
    public async Task<IActionResult> TaskStatus(Guid id, TaskStatusInput input, CancellationToken ct) => Ok(await service.TaskStatusAsync(id, input.Status, ct));
}

public sealed record DeadlineInput(DateOnly? DueDate);
public sealed record PrintInput(string PrintStatus);
public sealed record AssignInput(Guid TemplateId);
public sealed record DiaryReviewInput(string? SupervisorMark);
public sealed record TaskStatusInput(string Status);
