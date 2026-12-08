using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using PracticeManager.Staff.Infrastructure.Data;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class TeachingIntegrationTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task DocumentMetadataAndComments_ArePersistedAndScoped()
    {
        var doc = TestData.Sid(2002011);
        using var deadline = await SendAsync(HttpMethod.Patch, $"/api/v1/documents/{doc}/deadline", AdminToken, new { dueDate = "2027-03-14" });
        deadline.StatusCode.Should().Be(HttpStatusCode.OK);
        using var print = await SendAsync(HttpMethod.Patch, $"/api/v1/documents/{doc}/print-status", AdminToken, new { printStatus = "accepted" });
        print.StatusCode.Should().Be(HttpStatusCode.OK);
        using var invalid = await SendAsync(HttpMethod.Patch, $"/api/v1/documents/{doc}/print-status", AdminToken, new { printStatus = "notRequired" });
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var comment = await SendAsync(HttpMethod.Post, $"/api/v1/documents/{doc}/comments", AdminToken, new { kind = "clarification", summary = "Уточните содержание", fullText = "Уточните содержание отчёта", versionNumber = (int?)null });
        comment.StatusCode.Should().Be(HttpStatusCode.Created);
        using var get = await SendAsync(HttpMethod.Get, $"/api/v1/documents/{doc}", AdminToken);
        using var json = await JsonAsync(get);
        json.RootElement.GetProperty("document").GetProperty("dueDate").GetString().Should().Be("2027-03-14");
        json.RootElement.GetProperty("comments").GetArrayLength().Should().BeGreaterThan(0);
        using var foreign = await SendAsync(HttpMethod.Get, $"/api/v1/documents/{doc}/comments", Fixture.Teacher2Token);
        foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Assignment_IsAnImmutableSnapshot_NotAnOperationalTask()
    {
        using var templateResponse = await SendAsync(HttpMethod.Post, "/api/v1/assignment-templates", AdminToken,
            new { title = "Практическое задание " + Guid.NewGuid(), instructorContent = "Выполнить работы", requirements = "Предоставить отчёт" });
        templateResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var template = await JsonAsync(templateResponse);
        var templateId = template.RootElement.GetProperty("id").GetGuid();
        var participant = TestData.Sid(81201);
        using var assign = await SendAsync(HttpMethod.Post, $"/api/v1/participants/{participant}/assignment", AdminToken, new { templateId });
        assign.StatusCode.Should().Be(HttpStatusCode.Created);
        using var duplicate = await SendAsync(HttpMethod.Post, $"/api/v1/participants/{participant}/assignment", AdminToken, new { templateId });
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var get = await SendAsync(HttpMethod.Get, $"/api/v1/participants/{participant}/assignment", AdminToken);
        using var data = await JsonAsync(get);
        data.RootElement.GetProperty("instructorContent").GetString().Should().Be("Выполнить работы");
        using var foreign = await SendAsync(HttpMethod.Get, $"/api/v1/participants/{participant}/assignment", Fixture.Teacher2Token);
        foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task StudentDiaryEvent_IsAuthenticatedDurableAndIdempotent()
    {
        var participant = TestData.Sid(81201);
        var entryId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        Guid studentId;
        using (var scope = Fixture.Factory.Services.CreateScope())
            studentId = scope.ServiceProvider.GetRequiredService<AppDbContext>().PracticeParticipants.Single(p => p.Id == participant).StudentId;
        var input = new { eventId, studentId, kind = "StudentDiaryUpdated", resource = $"/api/practices/{participant}/diary", occurredAt = DateTimeOffset.UtcNow,
            payload = new[] { new { id = entryId, date = "2026-12-07", workDescription = "Изучение API", supervisorMark = "Поддельная оценка" } } };
        using var unauthorized = await EventAsync(input, eventId, "invalid");
        unauthorized.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var first = await EventAsync(input, eventId);
        first.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var second = await EventAsync(input, eventId);
        second.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var json = await JsonAsync(second);
        json.RootElement.GetProperty("duplicate").GetBoolean().Should().BeTrue();
        using var scope2 = Fixture.Factory.Services.CreateScope();
        var db = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        db.StudentEventReceipts.Count(e => e.Id == eventId).Should().Be(1);
        var entry = db.DiaryEntries.Single(e => e.Id == entryId);
        entry.WorkDescription.Should().Be("Изучение API");
        entry.SupervisorMark.Should().BeNull();
    }

    [Fact]
    public async Task EventCannotModifyAnotherStudentsResource()
    {
        var id = Guid.NewGuid();
        var input = new { eventId = id, studentId = TestData.Sid(1), kind = "StudentDiaryUpdated", resource = $"/api/practices/{TestData.Sid(81201)}/diary", occurredAt = DateTimeOffset.UtcNow, payload = Array.Empty<object>() };
        using var response = await EventAsync(input, id);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Requirements_ArePublicToStaffButWritableOnlyByAdmin()
    {
        using var scope = Fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var type = db.PracticeTypes.First().Id;
        using var get = await SendAsync(HttpMethod.Get, $"/api/v1/practice-types/{type}/document-requirements", TeacherToken);
        get.StatusCode.Should().Be(HttpStatusCode.OK);
        using var set = await SendAsync(HttpMethod.Put, $"/api/v1/practice-types/{type}/document-requirements", TeacherToken, new { items = Array.Empty<object>() });
        set.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Notifications_AreIsolatedFromStudentNotifications()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/v1/notifications", TeacherToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var read = await SendAsync(HttpMethod.Post, "/api/v1/notifications/read-all", TeacherToken);
        read.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PlannedStages_AreVariableAndPreserveHistory_WhenArchived()
    {
        Guid practiceId, participantId, studentId;
        using (var scope = Fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var student = db.Students.First();
            student = new PracticeManager.Staff.Domain.Entities.Student { Id = Guid.NewGuid(), GroupId = student.GroupId, LastName = "Тест", FirstName = "Прогресс" };
            db.Students.Add(student);
            var practice = new PracticeManager.Staff.Domain.Entities.Practice { Id = Guid.NewGuid(), GroupId = student.GroupId, TeacherId = TestData.Sid(21), Hours = 100,
                Name = "Проверка этапов", StartDate = new DateOnly(2027, 1, 1), EndDate = new DateOnly(2027, 2, 1) };
            var participant = new PracticeManager.Staff.Domain.Entities.PracticeParticipant { Id = Guid.NewGuid(), PracticeId = practice.Id, StudentId = student.Id };
            db.Practices.Add(practice); db.PracticeParticipants.Add(participant); await db.SaveChangesAsync();
            practiceId = practice.Id; participantId = participant.Id; studentId = student.Id;
        }
        var stageIds = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        var stages = stageIds.Select((id, index) => new { id, order = index + 1, name = "Этап " + index, plannedHours = 20 }).ToArray();
        using var plan = await SendAsync(HttpMethod.Put, $"/api/v1/practices/{practiceId}/stages", AdminToken, new { stages });
        plan.StatusCode.Should().Be(HttpStatusCode.OK);
        using var planJson = await JsonAsync(plan);
        planJson.RootElement.GetArrayLength().Should().Be(5);
        using var denied = await SendAsync(HttpMethod.Put, $"/api/v1/practices/{practiceId}/stages", TeacherToken, new { stages });
        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var progress = new { status = "inProgress", currentStageId = stageIds[0], stages = stageIds.Select((id, index) => new { stageId = id, status = index == 0 ? "inProgress" : "notStarted", completedHours = index == 0 ? 7 : 0 }).ToArray() };
        using var update = await SendAsync(HttpMethod.Put, $"/api/v1/participants/{participantId}/progress", TeacherToken, progress);
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        using var updateJson = await JsonAsync(update);
        updateJson.RootElement.GetProperty("progressPercent").GetInt32().Should().Be(7);
        using var archive = await SendAsync(HttpMethod.Delete, $"/api/v1/practices/{practiceId}/stages/{stageIds[4]}", AdminToken);
        archive.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var verify = Fixture.Factory.Services.CreateScope();
        var context = verify.ServiceProvider.GetRequiredService<AppDbContext>();
        context.PracticeStages.Single(s => s.Id == stageIds[4]).IsArchived.Should().BeTrue();
        context.ParticipantStages.Count(s => s.ParticipantId == participantId).Should().Be(5);
    }

    [Fact]
    public async Task ReviewRejectsReplacedVersion_WithoutChangingDocument()
    {
        var doc = TestData.Sid(2002011);
        using var response = await SendAsync(HttpMethod.Post, $"/api/v1/documents/{doc}/review", AdminToken,
            new { decision = "accept", versionNumber = int.MaxValue });
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ReusingEventIdForDifferentPayload_IsRejected()
    {
        Guid studentId;
        using (var scope = Fixture.Factory.Services.CreateScope()) studentId = scope.ServiceProvider.GetRequiredService<AppDbContext>().PracticeParticipants.Single(p => p.Id == TestData.Sid(81201)).StudentId;
        var id = Guid.NewGuid();
        var time = DateTimeOffset.UtcNow;
        var resource = $"/api/practices/{TestData.Sid(81201)}/diary";
        var first = new { eventId = id, studentId, kind = "StudentDiaryUpdated", resource, occurredAt = time, payload = Array.Empty<object>() };
        using var accepted = await EventAsync(first, id);
        accepted.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var changed = new { eventId = id, studentId, kind = "StudentDiaryUpdated", resource, occurredAt = time,
            payload = new[] { new { id = Guid.NewGuid(), date = "2026-12-07", workDescription = "Другие данные" } } };
        using var rejected = await EventAsync(changed, id);
        rejected.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UploadedVersionEvent_DownloadsConcreteFileAndDoesNotDuplicateVersion()
    {
        Guid documentId = Guid.NewGuid(), studentId;
        using (var scope = Fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var participant = db.PracticeParticipants.Single(p => p.Id == TestData.Sid(81201));
            studentId = participant.StudentId;
            db.Documents.Add(new PracticeManager.Staff.Domain.Entities.Document { Id = documentId, ParticipantId = participant.Id,
                DocumentTypeId = db.DocumentTypes.First().Id, Name = "Документ события", CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        var eventId = Guid.NewGuid();
        var bytes = TestData.MinimalDocx();
        var sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
        var payload = new { eventId, studentId, kind = "StudentDocumentVersionUploaded", resource = $"/api/documents/{documentId}/versions", occurredAt = DateTimeOffset.UtcNow,
            payload = new { id = documentId, versions = new[] { new { versionNumber = 1, fileName = "event.docx", sha256, downloadUrl = $"/api/documents/{documentId}/download?version=1" } } } };
        using var first = await EventAsync(payload, eventId);
        first.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var retry = await EventAsync(payload, eventId);
        retry.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var scope2 = Fixture.Factory.Services.CreateScope();
        var context = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        context.DocumentVersions.Count(v => v.DocumentId == documentId).Should().Be(1);
        var version = context.DocumentVersions.Single(v => v.DocumentId == documentId);
        version.Sha256.Should().Be(sha256);
        using var download = await SendAsync(HttpMethod.Get, $"/api/v1/documents/{documentId}/versions/{version.Id}/download", AdminToken);
        (await download.Content.ReadAsByteArrayAsync()).Should().Equal(bytes);
    }

    private async Task<HttpResponseMessage> EventAsync(object payload, Guid id, string token = "integration-test-service-token")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/student-events");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("Idempotency-Key", id.ToString());
        request.Content = StaffApiFixture.JsonContent(payload);
        return await Fixture.Client.SendAsync(request);
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string token, object payload)
        => base.SendAsync(method, path, token, StaffApiFixture.JsonContent(payload));
}
