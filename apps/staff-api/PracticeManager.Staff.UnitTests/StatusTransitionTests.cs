using FluentAssertions;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Services;
using PracticeManager.Staff.Domain.Entities;
using PracticeManager.Staff.Domain.Enums;
using Xunit;
using TaskStatus = PracticeManager.Staff.Domain.Enums.TaskStatus;

namespace PracticeManager.Staff.UnitTests;

public sealed class StatusTransitionTests
{
    private static readonly DateTimeOffset Clock = new(2026, 9, 1, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(PracticeStatus.draft, "planned", PracticeStatus.planned)]
    [InlineData(PracticeStatus.draft, "cancelled", PracticeStatus.cancelled)]
    [InlineData(PracticeStatus.planned, "active", PracticeStatus.active)]
    [InlineData(PracticeStatus.planned, "cancelled", PracticeStatus.cancelled)]
    [InlineData(PracticeStatus.active, "completed", PracticeStatus.completed)]
    [InlineData(PracticeStatus.active, "cancelled", PracticeStatus.cancelled)]
    public async Task PracticeChangeStatus_AllowsDeclaredTransitions(PracticeStatus from, string target, PracticeStatus expected)
    {
        var db = new FakeAppDbContext();
        var practice = NewPractice(from, Guid.NewGuid());
        db.Set<Practice>().Items.Add(practice);
        var service = new PracticeService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        await service.ChangeStatusAsync(practice.Id, target);

        practice.Status.Should().Be(expected);
    }

    [Theory]
    [InlineData(PracticeStatus.draft, "active")]
    [InlineData(PracticeStatus.active, "planned")]
    [InlineData(PracticeStatus.completed, "cancelled")]
    [InlineData(PracticeStatus.cancelled, "planned")]
    public async Task PracticeChangeStatus_RejectsForbiddenTransitions(PracticeStatus from, string target)
    {
        var db = new FakeAppDbContext();
        var practice = NewPractice(from, Guid.NewGuid());
        db.Set<Practice>().Items.Add(practice);
        var service = new PracticeService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        var act = () => service.ChangeStatusAsync(practice.Id, target);

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(409);
        practice.Status.Should().Be(from);
    }

    [Theory]
    [InlineData("draft")]
    [InlineData("unknown")]
    public async Task PracticeChangeStatus_RejectsInvalidTarget(string target)
    {
        var db = new FakeAppDbContext();
        var practice = NewPractice(PracticeStatus.draft, Guid.NewGuid());
        db.Set<Practice>().Items.Add(practice);
        var service = new PracticeService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        var act = () => service.ChangeStatusAsync(practice.Id, target);

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task PracticeChangeStatus_RequiresTeacherBeforeActivation()
    {
        var db = new FakeAppDbContext();
        var practice = NewPractice(PracticeStatus.planned, null);
        db.Set<Practice>().Items.Add(practice);
        var service = new PracticeService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        var act = () => service.ChangeStatusAsync(practice.Id, "active");

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task PracticeChangeStatus_RequiresAdmin()
    {
        var db = new FakeAppDbContext();
        var practice = NewPractice(PracticeStatus.draft, Guid.NewGuid());
        db.Set<Practice>().Items.Add(practice);
        var service = new PracticeService(db, new FakeCurrentUser(isAdmin: false, teacherId: practice.TeacherId), new FixedTimeProvider(Clock));

        var act = () => service.ChangeStatusAsync(practice.Id, "planned");

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(403);
    }

    [Theory]
    [InlineData(ContractStatus.draft, "onApproval", ContractStatus.onApproval)]
    [InlineData(ContractStatus.onApproval, "draft", ContractStatus.draft)]
    [InlineData(ContractStatus.active, "expired", ContractStatus.expired)]
    [InlineData(ContractStatus.active, "terminated", ContractStatus.terminated)]
    [InlineData(ContractStatus.expired, "terminated", ContractStatus.terminated)]
    public async Task ContractChangeStatus_AllowsDeclaredTransitions(ContractStatus from, string target, ContractStatus expected)
    {
        var db = new FakeAppDbContext();
        var contract = NewContract(from);
        db.Set<ContractEntity>().Items.Add(contract);
        db.Set<ContractFile>().Items.Add(new ContractFile
        {
            Id = Guid.NewGuid(), ContractId = contract.Id, Kind = ContractFileKind.generated, Version = 1
        });
        db.Set<PracticeContract>().Items.Add(new PracticeContract { ContractId = contract.Id, PracticeId = Guid.NewGuid() });
        var service = NewContractService(db);

        await service.ChangeStatusAsync(contract.Id, target);

        contract.Status.Should().Be(expected);
    }

    [Theory]
    [InlineData(ContractStatus.draft, "active")]
    [InlineData(ContractStatus.onApproval, "expired")]
    [InlineData(ContractStatus.expired, "active")]
    [InlineData(ContractStatus.terminated, "draft")]
    public async Task ContractChangeStatus_RejectsForbiddenTransitions(ContractStatus from, string target)
    {
        var db = new FakeAppDbContext();
        var contract = NewContract(from);
        db.Set<ContractEntity>().Items.Add(contract);
        var service = NewContractService(db);

        var act = () => service.ChangeStatusAsync(contract.Id, target);

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(409);
        contract.Status.Should().Be(from);
    }

    [Fact]
    public async Task ContractChangeStatus_RejectsInvalidTarget()
    {
        var db = new FakeAppDbContext();
        var contract = NewContract(ContractStatus.draft);
        db.Set<ContractEntity>().Items.Add(contract);

        var act = () => NewContractService(db).ChangeStatusAsync(contract.Id, "unknown");

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task ContractChangeStatus_RequiresGeneratedFileForActivation()
    {
        var db = new FakeAppDbContext();
        var contract = NewContract(ContractStatus.onApproval);
        db.Set<ContractEntity>().Items.Add(contract);
        db.Set<PracticeContract>().Items.Add(new PracticeContract { ContractId = contract.Id, PracticeId = Guid.NewGuid() });

        var act = () => NewContractService(db).ChangeStatusAsync(contract.Id, "active");

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task ContractChangeStatus_RequiresLinkedPracticeForActivation()
    {
        var db = new FakeAppDbContext();
        var contract = NewContract(ContractStatus.onApproval);
        db.Set<ContractEntity>().Items.Add(contract);
        db.Set<ContractFile>().Items.Add(new ContractFile
        {
            Id = Guid.NewGuid(), ContractId = contract.Id, Kind = ContractFileKind.generated, Version = 1
        });

        var act = () => NewContractService(db).ChangeStatusAsync(contract.Id, "active");

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task DocumentReview_AcceptSetsStatusAndCreatesReviewAndNotification()
    {
        var db = new FakeAppDbContext();
        var document = SeedDocument(db, DocumentStatus.submitted);
        var user = new FakeCurrentUser();
        var service = new DocumentService(db, user, null!, new FixedTimeProvider(Clock));

        await service.ReviewAsync(document.Id, "accept", null);

        document.Status.Should().Be(DocumentStatus.accepted);
        document.ReviewedByUserId.Should().Be(user.UserId);
        db.Set<DocumentReview>().Items.Should().ContainSingle()
            .Which.Decision.Should().Be(ReviewDecision.accept);
        db.Set<Notification>().Items.Should().ContainSingle()
            .Which.Title.Should().Be("Документ принят");
    }

    [Fact]
    public async Task DocumentReview_ReturnSetsStatusAndRequiresMeaningfulComment()
    {
        var db = new FakeAppDbContext();
        var document = SeedDocument(db, DocumentStatus.submitted);
        var service = new DocumentService(db, new FakeCurrentUser(), null!, new FixedTimeProvider(Clock));

        var shortComment = () => service.ReviewAsync(document.Id, "return", "нет");
        (await shortComment.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(400);

        await service.ReviewAsync(document.Id, "return", "  доработайте раздел  ");

        document.Status.Should().Be(DocumentStatus.returned);
        db.Set<DocumentReview>().Items.Single().Comment.Should().Be("доработайте раздел");
    }

    [Fact]
    public async Task DocumentReview_RejectsNotUploadedDocument()
    {
        var db = new FakeAppDbContext();
        var document = SeedDocument(db, DocumentStatus.notUploaded);
        var service = new DocumentService(db, new FakeCurrentUser(), null!, new FixedTimeProvider(Clock));

        var act = () => service.ReviewAsync(document.Id, "accept", null);

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task DocumentReview_RejectsDocumentWithoutUploadedVersion()
    {
        var db = new FakeAppDbContext();
        var document = SeedDocument(db, DocumentStatus.draft);
        document.CurrentVersionId = null;
        var service = new DocumentService(db, new FakeCurrentUser(), null!, new FixedTimeProvider(Clock));

        var act = () => service.ReviewAsync(document.Id, "accept", null);

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task TaskReview_UpdatesAllTasksInGroup()
    {
        var db = new FakeAppDbContext();
        var (_, tasks) = SeedTasks(db);
        var service = new TaskService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        await service.ReviewAsync(tasks[0].Id, "accept", "принято");

        tasks.Should().OnlyContain(task => task.Status == TaskStatus.accepted);
        tasks.Should().OnlyContain(task => task.TeacherComment == "принято");
        tasks.Should().OnlyContain(task => task.ReviewedAt == Clock);
    }

    [Fact]
    public async Task TaskReview_ReturnRequiresCommentAndSetsReturnedStatus()
    {
        var db = new FakeAppDbContext();
        var (_, tasks) = SeedTasks(db);
        var service = new TaskService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        var shortComment = () => service.ReviewAsync(tasks[0].Id, "return", "нет");
        (await shortComment.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(400);

        await service.ReviewAsync(tasks[0].Id, "return", "переделайте задание");

        tasks.Should().OnlyContain(task => task.Status == TaskStatus.returned);
    }

    [Fact]
    public async Task TaskDelete_RemovesAssignedGroupTasks()
    {
        var db = new FakeAppDbContext();
        var (_, tasks) = SeedTasks(db);
        var service = new TaskService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        var act = () => service.DeleteAsync(tasks[0].Id);

        await act.Should().NotThrowAsync();
        db.Set<PracticeTask>().Items.Should().BeEmpty();
    }

    [Fact]
    public async Task TaskDelete_RejectsReviewedTasks()
    {
        var db = new FakeAppDbContext();
        var (_, tasks) = SeedTasks(db);
        tasks[0].Status = TaskStatus.accepted;
        var service = new TaskService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        var act = () => service.DeleteAsync(tasks[0].Id);

        (await act.Should().ThrowAsync<ServiceException>()).Which.StatusCode.Should().Be(409);
        db.Set<PracticeTask>().Items.Should().HaveCount(2);
    }

    private static Practice NewPractice(PracticeStatus status, Guid? teacherId)
        => new()
        {
            Id = Guid.NewGuid(),
            Name = "Практика",
            Status = status,
            TeacherId = teacherId,
            StartDate = new DateOnly(2027, 3, 1),
            EndDate = new DateOnly(2027, 3, 14)
        };

    private static ContractEntity NewContract(ContractStatus status)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = Guid.NewGuid(),
            Number = "1/2026",
            Status = status,
            ValidFrom = new DateOnly(2026, 9, 1),
            ValidTo = new DateOnly(2027, 8, 31)
        };

    private static ContractService NewContractService(FakeAppDbContext db)
        => new(db, new FakeCurrentUser(), null!, null!, new FixedTimeProvider(Clock));

    private static Document SeedDocument(FakeAppDbContext db, DocumentStatus status)
    {
        var practiceId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var participant = new PracticeParticipant { Id = Guid.NewGuid(), PracticeId = practiceId, StudentId = studentId };
        db.Set<Practice>().Items.Add(new Practice { Id = practiceId, Name = "Практика" });
        db.Set<PracticeParticipant>().Items.Add(participant);
        db.Set<Student>().Items.Add(new Student
        {
            Id = studentId, LastName = "Петров", FirstName = "Сергей", MiddleName = "Андреевич"
        });
        var versionId = Guid.NewGuid();
        db.Set<DocumentVersion>().Items.Add(new DocumentVersion { Id = versionId, DocumentId = Guid.Empty });
        var document = new Document
        {
            Id = Guid.NewGuid(),
            ParticipantId = participant.Id,
            DocumentTypeId = Guid.NewGuid(),
            Name = "Дневник",
            Status = status,
            CurrentVersionId = versionId
        };
        db.Set<Document>().Items.Add(document);
        db.Set<DocumentVersion>().Items.Single().DocumentId = document.Id;
        return document;
    }

    private static (PracticeParticipant Participant, List<PracticeTask> Tasks) SeedTasks(FakeAppDbContext db)
    {
        var practiceId = Guid.NewGuid();
        var participant = new PracticeParticipant { Id = Guid.NewGuid(), PracticeId = practiceId, StudentId = Guid.NewGuid() };
        db.Set<Practice>().Items.Add(new Practice { Id = practiceId, Name = "Практика" });
        db.Set<PracticeParticipant>().Items.Add(participant);
        var groupId = Guid.NewGuid();
        var tasks = new List<PracticeTask>
        {
            new() { Id = Guid.NewGuid(), ParticipantId = participant.Id, PracticeId = practiceId, GroupTaskId = groupId, Title = "Задание 1", Status = TaskStatus.assigned },
            new() { Id = Guid.NewGuid(), ParticipantId = participant.Id, PracticeId = practiceId, GroupTaskId = groupId, Title = "Задание 2", Status = TaskStatus.assigned }
        };
        db.Set<PracticeTask>().Items.AddRange(tasks);
        return (participant, tasks);
    }
}
