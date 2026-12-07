using System.Net;
using System.Net.Http.Json;

namespace PracticeManager.Api.Services.ExternalApis;

public sealed class StaffApiAdapterHandler(IServiceScopeFactory scopes, string source,
    ILogger<StaffApiAdapterHandler> logger) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.AbsolutePath;
        if (request.Method == HttpMethod.Post && path == "/api/v1/student-events")
        {
            logger.LogWarning("Missing Staff API STUB: POST /api/v1/student-events is not implemented; event remains in outbox.");
            return new HttpResponseMessage(HttpStatusCode.NotImplemented)
            {
                Content = JsonContent.Create(new { detail = "Нужен API приёма студенческих событий. Данные не доставлены в Staff API." })
            };
        }
        var segments = path.Trim('/').Split('/');
        if (request.Method != HttpMethod.Get || segments.Length != 5 || segments[0] != "api" ||
            segments[1] != "v1" || segments[2] != "students" || !Guid.TryParse(segments[3], out var studentId))
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        using var scope = scopes.CreateScope();
        var adapter = scope.ServiceProvider.GetRequiredService<StaffSnapshotAdapter>();
        if (source == "Academic" && segments[4] == "academic-snapshot")
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(await adapter.AcademicAsync(studentId, ct)) };
        if (source == "Teacher" && segments[4] == "teaching-snapshot")
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(await adapter.TeachingAsync(studentId, ct)) };
        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }
}
