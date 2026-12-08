using Microsoft.EntityFrameworkCore;
using PracticeManager.Api.Contracts;
using PracticeManager.Api.Data;
using PracticeManager.Api.Domain.Entities;
using PracticeManager.Api.Domain.Enums;
using PracticeManager.Api.Services;
using PracticeManager.Api.Services.ExternalApis;

namespace PracticeManager.Api.Features.Integrations;

// Test receivers, not public staff endpoints. Never enable on a public deployment.
public static class IntegrationStubEndpoints
{
    public static void MapIntegrationStubs(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("IntegrationStubs:Enabled")) return;
        app.Logger.LogWarning("Integration stubs enabled: unauthenticated test writes are available.");
        var group = app.MapGroup("/api/integration-stubs").WithTags("Integration stubs (test only)");

        group.MapGet("/academic-snapshot", async (AcademicApiClient client, CurrentStudentProvider current, CancellationToken ct) =>
            Results.Ok(await client.GetStudentAsync(current.StudentId, ct)));
        group.MapGet("/teaching-snapshot", async (TeacherApiClient client, CurrentStudentProvider current, CancellationToken ct) =>
            Results.Ok(await client.GetStudentAsync(current.StudentId, ct)));

        group.MapGet("/catalog", async (AppDbContext db) => Results.Ok(new
        {
            mode = "stub",
            practices = await db.Practices.AsNoTracking().Select(p => new
            {
                p.Id, p.GroupId, p.TeacherId, p.CurriculumPracticeId, p.ProfessionalModuleId,
                p.Name, p.StartDate, p.EndDate, p.Hours,
                stages = p.Stages.Select(s => new { s.Id, s.Order, s.Name, s.Course, s.Semester,
                    s.PlannedStart, s.PlannedEnd, s.PlannedHours, s.IsArchived })
            }).ToListAsync(),
            participants = await db.PracticeParticipants.AsNoTracking().Select(p => new
                { p.Id, p.PracticeId, p.StudentId, p.OrganizationId, p.CurrentStageId }).ToListAsync()
        }));

        group.MapPut("/academic/practices/{practiceId:guid}/plan", async (
            Guid practiceId, AcademicPlanInput input, AppDbContext db) =>
        {
            var practice = await db.Practices.Include(p => p.Stages).FirstOrDefaultAsync(p => p.Id == practiceId);
            if (practice == null) return Results.NotFound();
            if (input.StartDate > input.EndDate || input.Hours < 0 || input.Stages == null ||
                input.Stages.Any(s => s == null) ||
                input.Stages.Select(s => s.Order).Distinct().Count() != input.Stages.Count ||
                input.Stages.Select(s => s.Id).Distinct().Count() != input.Stages.Count ||
                input.Stages.Any(s => s.Id == Guid.Empty || s.Order < 1 ||
                    string.IsNullOrWhiteSpace(s.Name) || s.PlannedHours < 0 || s.Course < 1 ||
                    s.Semester < 1 || s.PlannedStart > s.PlannedEnd ||
                    s.PlannedStart < input.StartDate || s.PlannedEnd > input.EndDate) ||
                input.Stages.Sum(s => (long)s.PlannedHours) != input.Hours)
                return Results.BadRequest(new { detail = "Нужны уникальные этапы с положительным порядком, корректные сроки и сумма часов практики." });
            var stageIds = input.Stages.Select(s => s.Id).ToList();
            if (await db.PracticeStages.AnyAsync(s => stageIds.Contains(s.Id) && s.PracticeId != practiceId))
                return Results.BadRequest(new { detail = "Этап принадлежит другой практике." });
            var progress = await db.ParticipantStages.Where(p => stageIds.Contains(p.StageId)).ToListAsync();
            if (progress.Any(p => p.CompletedHours > input.Stages.Single(s => s.Id == p.StageId).PlannedHours))
                return Results.Conflict(new { detail = "Плановые часы меньше уже выполненных." });
            practice.StartDate = input.StartDate;
            practice.EndDate = input.EndDate;
            practice.Hours = input.Hours;
            foreach (var stage in practice.Stages) stage.IsArchived = !stageIds.Contains(stage.Id);
            var participants = await db.PracticeParticipants.Where(p => p.PracticeId == practiceId).ToListAsync();
            foreach (var participant in participants)
                if (participant.CurrentStageId.HasValue && !stageIds.Contains(participant.CurrentStageId.Value)) participant.CurrentStageId = null;
            foreach (var source in input.Stages)
            {
                var stage = practice.Stages.FirstOrDefault(s => s.Id == source.Id);
                if (stage == null)
                {
                    stage = new PracticeStage { Id = source.Id, PracticeId = practiceId };
                    practice.Stages.Add(stage);
                    db.PracticeStages.Add(stage);
                }
                stage.IsArchived = false;
                stage.Order = source.Order;
                stage.Name = source.Name.Trim();
                stage.Course = source.Course;
                stage.Semester = source.Semester;
                stage.PlannedStart = source.PlannedStart;
                stage.PlannedEnd = source.PlannedEnd;
                stage.PlannedHours = source.PlannedHours;
            }
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        group.MapPut("/teacher/participants/{participantId:guid}/progress", async (
            Guid participantId, TeacherProgressInput input, AppDbContext db) =>
        {
            var participant = await db.PracticeParticipants.Include(p => p.Practice)!.ThenInclude(p => p!.Stages)
                .Include(p => p.StageProgress).FirstOrDefaultAsync(p => p.Id == participantId);
            if (participant == null) return Results.NotFound();
            var statuses = new Dictionary<string, ParticipantStatus>
            {
                ["notStarted"] = ParticipantStatus.NotStarted, ["inProgress"] = ParticipantStatus.InProgress,
                ["completed"] = ParticipantStatus.Completed
            };
            var stageStatuses = new Dictionary<string, StageStatus>
            {
                ["notStarted"] = StageStatus.NotStarted, ["inProgress"] = StageStatus.InProgress,
                ["completed"] = StageStatus.Completed
            };
            var stages = participant.Practice!.Stages.Where(s => !s.IsArchived).ToList();
            if (input.Status == null || !statuses.TryGetValue(input.Status, out var status) ||
                input.Stages == null || input.Stages.Any(s => s == null) || input.Stages.Count != stages.Count ||
                input.Stages.Select(s => s.StageId).Distinct().Count() != stages.Count ||
                input.Stages.Any(s => s.Status == null || !stageStatuses.ContainsKey(s.Status) ||
                    !stages.Any(stage => stage.Id == s.StageId && s.CompletedHours >= 0 && s.CompletedHours <= stage.PlannedHours)) ||
                (input.CurrentStageId.HasValue && !stages.Any(s => s.Id == input.CurrentStageId)) ||
                input.Stages.Count(s => s.Status == "inProgress") > 1 ||
                (status == ParticipantStatus.NotStarted && input.Stages.Any(s => s.Status != "notStarted" || s.CompletedHours != 0)) ||
                (status == ParticipantStatus.Completed && input.Stages.Any(s => s.Status != "completed")) ||
                (status == ParticipantStatus.InProgress && !input.Stages.Any(s => s.StageId == input.CurrentStageId && s.Status == "inProgress")))
                return Results.BadRequest(new { detail = "Некорректный статус, текущий этап или часы этапов." });
            participant.Practice.Status = status;
            // Practice.Status is group-wide; keep its legacy participant copies consistent.
            var peers = await db.PracticeParticipants.Where(p => p.PracticeId == participant.PracticeId).ToListAsync();
            foreach (var peer in peers) peer.Status = status;
            participant.CurrentStageId = input.CurrentStageId;
            foreach (var source in input.Stages)
            {
                var row = participant.StageProgress.FirstOrDefault(s => s.StageId == source.StageId);
                if (row == null)
                {
                    row = new ParticipantStage { Id = Guid.NewGuid(), ParticipantId = participantId, StageId = source.StageId };
                    participant.StageProgress.Add(row);
                    db.ParticipantStages.Add(row);
                }
                row.Status = stageStatuses[source.Status];
                row.CompletedHours = source.CompletedHours;
                row.CompletedAt = row.Status == StageStatus.Completed ? row.CompletedAt ?? DateTimeOffset.UtcNow : null;
            }
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        group.MapPost("/teacher/documents/{documentId:guid}/review", async (
            Guid documentId, TeacherReviewInput input, AppDbContext db, DocumentStatusPolicy policy) =>
        {
            var document = await db.Documents.Include(d => d.CurrentVersion)
                .FirstOrDefaultAsync(d => d.Id == documentId && d.DeletedAt == null);
            if (document == null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(input.AuthorName) || input.Decision is not ("accept" or "return") ||
                (input.Decision == "return" && string.IsNullOrWhiteSpace(input.Comment)))
                return Results.BadRequest(new { detail = "Укажите автора, решение accept/return и причину возврата." });
            if (document.CurrentVersion?.VersionNumber != input.VersionNumber)
                return Results.Conflict(new { detail = "Версия документа изменилась." });
            document.Status = policy.Apply(document.Status, input.Decision == "accept"
                ? DocumentTransitionTrigger.Accept : DocumentTransitionTrigger.Return);
            document.UpdatedAt = DateTimeOffset.UtcNow;
            var comment = input.Comment?.Trim() ?? "Документ принят.";
            db.TeacherComments.Add(new TeacherComment
            {
                Id = Guid.NewGuid(), DocumentId = documentId, VersionNumber = input.VersionNumber,
                AuthorName = input.AuthorName.Trim(), Kind = input.Decision == "accept" ? "acceptance" : "return",
                Summary = comment.Length > 160 ? comment[..160] : comment, FullText = comment,
                CreatedAt = document.UpdatedAt
            });
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
