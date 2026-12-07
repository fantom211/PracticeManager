using System.Text.Json;
using PracticeManager.Api.Contracts;
using PracticeManager.Api.Data;
using PracticeManager.Api.Domain.Entities;
using PracticeManager.Api.Services;
using PracticeManager.Api.Services.ExternalApis;

namespace PracticeManager.Api.Middleware;

public sealed class ExternalApisMiddleware(RequestDelegate next)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async System.Threading.Tasks.Task InvokeAsync(HttpContext context, ExternalWorkspaceSynchronizer synchronizer,
        AppDbContext db, CurrentStudentProvider current)
    {
        var path = context.Request.Path;
        if (context.GetEndpoint() == null || !path.StartsWithSegments("/api") ||
            path.StartsWithSegments("/api/integration-stubs") || path.StartsWithSegments("/api/notifications"))
        {
            await next(context);
            return;
        }
        await synchronizer.RefreshAsync(current.StudentId, context.RequestAborted);

        var kind = ChangeKind(context.Request);
        if (kind == null)
        {
            await next(context);
            return;
        }

        // Commit the student mutation and its outgoing event before returning success to the browser.
        var original = context.Response.Body;
        await using var response = new MemoryStream();
        await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
        context.Response.Body = response;
        try
        {
            await next(context);
            if (context.Response.StatusCode < 400)
            {
                response.Position = 0;
                using var payload = response.Length == 0 ? JsonDocument.Parse("{}") : await JsonDocument.ParseAsync(response, cancellationToken: context.RequestAborted);
                var eventId = Guid.NewGuid();
                var now = DateTimeOffset.UtcNow;
                var change = new StudentChangeEvent(eventId, current.StudentId, kind, path.Value!, now, payload.RootElement.Clone());
                db.StudentOutboxMessages.Add(new StudentOutboxMessage
                {
                    Id = eventId, CreatedAt = now, NextAttemptAt = now,
                    Payload = JsonSerializer.Serialize(change, Json)
                });
                await db.SaveChangesAsync(context.RequestAborted);
                await transaction.CommitAsync(context.RequestAborted);
                context.Response.Headers["X-Teacher-Delivery"] = "queued";
            }
            else
            {
                await transaction.RollbackAsync(context.RequestAborted);
            }
            context.Response.Body = original;
            response.Position = 0;
            await response.CopyToAsync(original, context.RequestAborted);
        }
        finally { context.Response.Body = original; }
    }

    private static string? ChangeKind(HttpRequest request)
    {
        if (request.Method is not ("POST" or "PUT" or "DELETE")) return null;
        var path = request.Path.Value ?? "";
        if (request.Path.StartsWithSegments("/api/documents"))
        {
            if (request.Method == "DELETE") return "StudentDocumentDeleted";
            if (path.EndsWith("/submit", StringComparison.Ordinal)) return "StudentDocumentSubmitted";
            if (path.EndsWith("/versions", StringComparison.Ordinal) || path.EndsWith("/generate", StringComparison.Ordinal)) return "StudentDocumentVersionUploaded";
            if (path.EndsWith("/content", StringComparison.Ordinal)) return "StudentDocumentContentUpdated";
        }
        if (request.Path.StartsWithSegments("/api/internships") && path.EndsWith("/assignment/report/submit", StringComparison.Ordinal))
            return "StudentAssignmentReportSubmitted";
        if (request.Path.StartsWithSegments("/api/internships") && path.EndsWith("/assignment/report", StringComparison.Ordinal))
            return "StudentAssignmentReportUpdated";
        if (request.Path.StartsWithSegments("/api/practices") && path.EndsWith("/diary", StringComparison.Ordinal))
            return "StudentDiaryUpdated";
        return null;
    }
}
