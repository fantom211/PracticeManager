using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Domain.Entities;
using PracticeManager.Staff.Domain.Enums;

namespace PracticeManager.Staff.Application.Services;

public sealed class StudentEventService(IAppDbContext db, TimeProvider clock, IStudentFileClient files, IFileStorage storage)
{
    public async Task<object> ReceiveAsync(StudentChangeEvent input, CancellationToken ct)
    {
        if (input.EventId == Guid.Empty || input.StudentId == Guid.Empty || input.OccurredAt == default || string.IsNullOrWhiteSpace(input.Resource) || string.IsNullOrWhiteSpace(input.Kind) || input.Payload.ValueKind == JsonValueKind.Undefined) throw Errors.BadRequest("Событие должно содержать eventId, studentId, kind, payload, resource и occurredAt");
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(input))));
        // A transaction-scoped PostgreSQL advisory lock serializes retries across API instances.
        await using var transaction = await db.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({BitConverter.ToInt64(input.StudentId.ToByteArray())})", ct);
        var receipt = await db.StudentEventReceipts.SingleOrDefaultAsync(e => e.Id == input.EventId, ct);
        if (receipt != null)
        {
            if (receipt.PayloadHash != hash) throw Errors.Conflict("eventId уже использован для другого события");
            await transaction.CommitAsync(ct);
            return new { accepted = true, duplicate = true, eventId = input.EventId };
        }
        var parts = input.Resource.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (input.Resource.Contains('?') || input.Resource.Contains('#') || input.Resource.Contains("..", StringComparison.Ordinal)) throw Errors.BadRequest("Ресурс должен быть относительным API-путём");
        if (parts.Length < 3 || parts[0] != "api" || !Guid.TryParse(parts[2], out var resourceId)) throw Errors.BadRequest("Некорректный путь ресурса события");
        PracticeParticipant participant;
        Document? document = null;
        if (input.Kind.StartsWith("StudentDocument", StringComparison.Ordinal) && parts[1] == "documents")
        {
            document = await db.Documents.SingleOrDefaultAsync(d => d.Id == resourceId, ct) ?? throw Errors.NotFound("Документ не сопоставлен: требуется общий UUID или предварительный импорт");
            participant = await db.PracticeParticipants.SingleAsync(p => p.Id == document.ParticipantId, ct);
        }
        else if (parts[1] is "practices" or "internships") participant = await db.PracticeParticipants.SingleOrDefaultAsync(p => p.Id == resourceId, ct) ?? throw Errors.NotFound("Участие не сопоставлено");
        else throw Errors.BadRequest("Ресурс не соответствует виду события");
        if (participant.StudentId != input.StudentId) throw Errors.Forbidden("Ресурс не принадлежит указанному студенту");
        var stale = await db.StudentEventReceipts.AnyAsync(e => e.StudentId == input.StudentId && e.Resource == input.Resource && e.OccurredAt > input.OccurredAt, ct);
        if (stale) throw Errors.Conflict("Получено устаревшее событие ресурса");
        var payload = input.Payload;
        if (payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty("document", out var wrapped)) payload = wrapped;
        switch (input.Kind)
        {
            case "StudentDocumentVersionUploaded":
            case "StudentDocumentSubmitted":
            case "StudentDocumentContentUpdated":
                if (document == null || document.DeletedAt != null) throw Errors.NotFound("Документ не найден");
                if (!payload.TryGetProperty("id", out var did) || did.GetGuid() != document.Id) throw Errors.BadRequest("ID документа в payload не совпадает с ресурсом");
                if (document.Status == DocumentStatus.accepted) throw Errors.Conflict("Принятый документ нельзя перезаписать студенческим событием");
                if (payload.TryGetProperty("versions", out var versions) && versions.ValueKind == JsonValueKind.Array)
                {
                    foreach (var version in versions.EnumerateArray().OrderBy(v => v.GetProperty("versionNumber").GetInt32()))
                    {
                        var number = version.GetProperty("versionNumber").GetInt32();
                        if (number < 1) throw Errors.BadRequest("Номер версии должен быть положительным");
                        var existing = await db.DocumentVersions.SingleOrDefaultAsync(v => v.DocumentId == document.Id && v.VersionNumber == number, ct);
                        var claimedHash = Text(version, "sha256");
                        var link = Text(version, "downloadUrl") ?? throw Errors.BadRequest("Версия должна содержать downloadUrl");
                        var uri = new Uri(new Uri("https://student.invalid"), link);
                        if (uri.AbsolutePath != $"/api/documents/{document.Id}/download") throw Errors.BadRequest("Ссылка на файл не соответствует документу события");
                        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
                        if (query["version"] != number.ToString(System.Globalization.CultureInfo.InvariantCulture)) throw Errors.BadRequest("Ссылка должна указывать конкретный номер версии");
                        var bytes = await files.DownloadAsync(link, ct);
                        var filename = Text(version, "fileName") ?? "document.docx";
                        var extension = Validation.UploadGuard.Validate(bytes, filename, [".docx", ".pdf"], 10 * 1024 * 1024);
                        var actualHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
                        if (claimedHash != null && !string.Equals(actualHash, claimedHash, StringComparison.OrdinalIgnoreCase)) throw Errors.Conflict("SHA256 скачанного файла не совпадает с событием");
                        if (existing != null)
                        {
                            if (!string.Equals(existing.Sha256, actualHash, StringComparison.OrdinalIgnoreCase)) throw Errors.Conflict("Файлы с одинаковым номером версии имеют разные SHA256");
                            continue;
                        }
                        var stored = await storage.SaveAsync(bytes, $"documents/{document.Id}", filename, extension == ".pdf" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ct);
                        var row = new DocumentVersion { Id = Guid.NewGuid(), DocumentId = document.Id, VersionNumber = number, FileName = filename,
                            FilePath = stored.RelativePath, ContentType = stored.ContentType, SizeBytes = stored.SizeBytes, Sha256 = actualHash, Source = DocumentSource.uploaded, CreatedAt = clock.GetUtcNow() };
                        db.DocumentVersions.Add(row);
                        document.CurrentVersionId = row.Id;
                    }
                }
                if (input.Kind == "StudentDocumentSubmitted" && document.CurrentVersionId == null) throw Errors.Conflict("Перед отправкой требуется версия файла");
                if (payload.TryGetProperty("content", out var content)) document.Content = content.ValueKind == JsonValueKind.Null ? null : content.GetString();
                if (input.Kind == "StudentDocumentSubmitted") document.Status = DocumentStatus.submitted;
                else if (input.Kind == "StudentDocumentVersionUploaded") document.Status = DocumentStatus.draft;
                document.UpdatedAt = clock.GetUtcNow();
                break;
            case "StudentDocumentDeleted":
                if (document == null || document.Status is not (DocumentStatus.submitted or DocumentStatus.returned)) throw Errors.Conflict("Документ нельзя удалить в текущем статусе");
                document.DeletedAt = clock.GetUtcNow();
                break;
            case "StudentDiaryUpdated":
                if (parts.Length != 4 || parts[3] != "diary" || payload.ValueKind != JsonValueKind.Array) throw Errors.BadRequest("Ожидается массив записей дневника");
                var entries = payload.Deserialize<List<DiaryEventInput>>(new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
                if (entries.Select(e => e.Id).Distinct().Count() != entries.Count || entries.Any(e => e.Id == Guid.Empty || string.IsNullOrWhiteSpace(e.WorkDescription))) throw Errors.BadRequest("Некорректные записи дневника");
                var entryIds = entries.Select(e => e.Id).ToArray();
                if (await db.DiaryEntries.AnyAsync(e => entryIds.Contains(e.Id) && e.ParticipantId != participant.Id, ct)) throw Errors.Forbidden("Запись дневника принадлежит другому участнику");
                var old = await db.DiaryEntries.Where(e => e.ParticipantId == participant.Id).ToListAsync(ct);
                foreach (var row in old.Where(e => !entryIds.Contains(e.Id))) db.DiaryEntries.Remove(row);
                foreach (var entry in entries)
                {
                    var row = old.SingleOrDefault(e => e.Id == entry.Id);
                    if (row == null) { row = new DiaryEntry { Id = entry.Id, ParticipantId = participant.Id }; db.DiaryEntries.Add(row); }
                    row.Date = entry.Date; row.WorkDescription = entry.WorkDescription; row.SortOrder = entries.IndexOf(entry);
                    // supervisorMark belongs to the teacher and is never overwritten by student input.
                }
                break;
            case "StudentAssignmentReportUpdated":
            case "StudentAssignmentReportSubmitted":
                if (parts.Length < 5 || parts[3] != "assignment" || parts[4] != "report") throw Errors.BadRequest("Некорректный путь отчёта");
                var assignment = await db.ParticipantAssignments.SingleOrDefaultAsync(a => a.ParticipantId == participant.Id, ct) ?? throw Errors.NotFound("Задание не выдано");
                if (assignment.ReportSubmittedAt != null) throw Errors.Conflict("Отправленный отчёт заблокирован");
                assignment.CompletedTasks = Text(payload, "completedTasks");
                assignment.AcquiredSkills = Text(payload, "acquiredSkills");
                assignment.DidacticUnits = Text(payload, "didacticUnits");
                assignment.ReportUpdatedAt = clock.GetUtcNow();
                if (input.Kind == "StudentAssignmentReportSubmitted")
                {
                    if (string.IsNullOrWhiteSpace(assignment.CompletedTasks) && string.IsNullOrWhiteSpace(assignment.AcquiredSkills) && string.IsNullOrWhiteSpace(assignment.DidacticUnits)) throw Errors.Conflict("Нельзя отправить пустой отчёт");
                    assignment.ReportSubmittedAt = clock.GetUtcNow();
                }
                break;
            default: throw Errors.BadRequest("Неизвестный вид студенческого события");
        }
        db.StudentEventReceipts.Add(new StudentEventReceipt { Id = input.EventId, StudentId = input.StudentId, Kind = input.Kind, Resource = input.Resource,
            Payload = input.Payload.GetRawText(), PayloadHash = hash, OccurredAt = input.OccurredAt, ReceivedAt = clock.GetUtcNow() });
        var teacherId = await db.Practices.Where(p => p.Id == participant.PracticeId).Select(p => p.TeacherId).SingleAsync(ct);
        var recipients = await db.Users.Where(u => u.IsActive && u.TeacherId == teacherId && teacherId != null).Select(u => u.Id).ToListAsync(ct);
        foreach (var recipient in recipients) db.TeacherNotifications.Add(new TeacherNotification { Id = Guid.NewGuid(), UserId = recipient,
            Title = "Изменения студента", Message = input.Kind switch
            {
                "StudentDiaryUpdated" => "Студент обновил дневник",
                "StudentAssignmentReportSubmitted" => "Студент отправил отчёт по заданию",
                "StudentAssignmentReportUpdated" => "Студент обновил отчёт по заданию",
                "StudentDocumentSubmitted" => "Студент отправил документ на проверку",
                "StudentDocumentDeleted" => "Студент удалил документ",
                "StudentDocumentContentUpdated" => "Студент изменил содержание документа",
                _ => "Студент загрузил новую версию документа"
            }, Link = document == null ? $"/participants/{participant.Id}" : $"/documents/{document.Id}", CreatedAt = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new { accepted = true, duplicate = false, eventId = input.EventId };
    }

    private static string? Text(JsonElement payload, string key) => payload.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

public sealed record StudentChangeEvent(Guid EventId, Guid StudentId, string Kind, string Resource, DateTimeOffset OccurredAt, JsonElement Payload);
public sealed record DiaryEventInput(Guid Id, DateOnly Date, string WorkDescription);
