using System.Text.Json;
using FluentAssertions;
using PracticeManager.Staff.Application.Services;
using PracticeManager.Staff.Domain.Entities;
using PracticeManager.Staff.Domain.Enums;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class DashboardTests
{
    [Fact]
    public async Task Summary_CountsActiveParticipantsAndMissingParticipants()
    {
        var db = new FakeAppDbContext();
        var activePractice = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var completedPractice = Guid.Parse("00000000-0000-0000-0000-000000000002");
        db.Set<Practice>().AddRange(
            new Practice { Id = activePractice, Name = "Активная", Status = PracticeStatus.active },
            new Practice { Id = completedPractice, Name = "Завершённая", Status = PracticeStatus.completed });

        var inProgress = Guid.Parse("00000000-0000-0000-0000-000000000011");
        var completed = Guid.Parse("00000000-0000-0000-0000-000000000012");
        var completedElsewhere = Guid.Parse("00000000-0000-0000-0000-000000000013");
        db.Set<PracticeParticipant>().AddRange(
            new PracticeParticipant { Id = inProgress, PracticeId = activePractice, StudentId = Guid.NewGuid(), Status = ParticipantStatus.inProgress },
            new PracticeParticipant { Id = completed, PracticeId = activePractice, StudentId = Guid.NewGuid(), Status = ParticipantStatus.completed },
            new PracticeParticipant { Id = completedElsewhere, PracticeId = completedPractice, StudentId = Guid.NewGuid(), Status = ParticipantStatus.completed });

        db.Set<Document>().AddRange(
            new Document { Id = Guid.NewGuid(), ParticipantId = inProgress, DocumentTypeId = Guid.NewGuid(), Status = DocumentStatus.notUploaded },
            new Document { Id = Guid.NewGuid(), ParticipantId = inProgress, DocumentTypeId = Guid.NewGuid(), Status = DocumentStatus.notUploaded },
            new Document { Id = Guid.NewGuid(), ParticipantId = completed, DocumentTypeId = Guid.NewGuid(), Status = DocumentStatus.submitted },
            new Document { Id = Guid.NewGuid(), ParticipantId = completedElsewhere, DocumentTypeId = Guid.NewGuid(), Status = DocumentStatus.accepted });

        var service = new DashboardService(db, new FakeCurrentUser(), new FixedTimeProvider(DateTimeOffset.UtcNow));
        using var summary = JsonSerializer.SerializeToDocument(await service.SummaryAsync());
        var root = summary.RootElement;

        root.GetProperty("activePractices").GetInt32().Should().Be(1);
        root.GetProperty("totalStudents").GetInt32().Should().Be(2);
        root.GetProperty("completedStudents").GetInt32().Should().Be(1);
        root.GetProperty("documentsOnReview").GetInt32().Should().Be(1);
        root.GetProperty("missingDocuments").GetInt32().Should().Be(1);
    }
}
