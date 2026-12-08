using System.Text.Json;
using FluentAssertions;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Dtos;
using PracticeManager.Staff.Application.Services;
using PracticeManager.Staff.Domain.Entities;
using PracticeManager.Staff.Domain.Enums;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class ProgressAndCompletenessTests
{
    private static readonly DateTimeOffset Clock = new(2026, 9, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SetParticipantStage_RecalculatesProgressAndCompletesParticipant()
    {
        var db = new FakeAppDbContext();
        var (participant, stages, _) = SeedProgress(db);
        var service = new PracticeService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));

        await service.SetParticipantStageAsync(participant.Id, stages[2].Id, "completed");

        participant.ProgressPercent.Should().Be(75);
        participant.Status.Should().Be(ParticipantStatus.inProgress);
        participant.CurrentStageId.Should().Be(stages[3].Id);
        db.Set<ParticipantStage>().Items.Count(s => s.CompletedAt == Clock).Should().Be(3);

        await service.SetParticipantStageAsync(participant.Id, stages[3].Id, "completed");

        participant.ProgressPercent.Should().Be(100);
        participant.Status.Should().Be(ParticipantStatus.completed);
    }

    [Fact]
    public async Task SetParticipantStage_TeacherCanStartOwnStage()
    {
        var db = new FakeAppDbContext();
        var (participant, stages, teacherId) = SeedProgress(db);
        var teacher = new FakeCurrentUser(isAdmin: false, teacherId: teacherId);
        var service = new PracticeService(db, teacher, new FixedTimeProvider(Clock));

        await service.SetParticipantStageAsync(participant.Id, stages[0].Id, "inProgress");
        db.ParticipantStages.Single(s => s.ParticipantId == participant.Id && s.StageId == stages[0].Id).Status.Should().Be(StageStatus.inProgress);
    }

    [Fact]
    public async Task AddStage_RecalculatesProgressFromCompletedStages()
    {
        var db = new FakeAppDbContext();
        var (participant, stages, _) = SeedProgress(db);
        participant.ProgressPercent = 0;
        foreach (var participantStage in db.Set<ParticipantStage>().Items)
            participantStage.Status = StageStatus.notStarted;
        db.Set<ParticipantStage>().Items.First(s => s.StageId == stages[0].Id).Status = StageStatus.completed;
        var service = new PracticeService(db, new FakeCurrentUser(), new FixedTimeProvider(Clock));
        using var body = JsonDocument.Parse("{\"name\":\"Дополнительный этап\"}");

        await service.AddStageAsync(participant.PracticeId, body.RootElement.Clone());

        participant.ProgressPercent.Should().Be(20);
        db.Set<ParticipantStage>().Items.Should().HaveCount(5);
    }

    [Fact]
    public async Task CreateContract_IncrementsPerYearNumberCounter()
    {
        var db = new FakeAppDbContext();
        var organizationId = Guid.NewGuid();
        db.Set<Organization>().Items.Add(new Organization { Id = organizationId, Name = "ООО «Тест»" });
        var service = new ContractService(db, new FakeCurrentUser(), null!, null!, new FixedTimeProvider(Clock));

        await service.CreateAsync(ContractBody(organizationId));
        await service.CreateAsync(ContractBody(organizationId));

        var counters = db.Set<Counter>().Items;
        counters.Should().ContainSingle();
        counters[0].Scope.Should().Be("contract");
        counters[0].Year.Should().Be(2026);
        counters[0].Value.Should().Be(2);
        db.Set<ContractEntity>().Items.Select(c => c.Number).Should().Equal("1/2026", "2/2026");
    }

    [Fact]
    public async Task GetPreviewValues_FormatsContractDatesAndBuildsBlockRows()
    {
        var db = new FakeAppDbContext();
        var organizationId = Guid.NewGuid();
        var contractId = Guid.NewGuid();
        var practiceId = Guid.NewGuid();
        var practiceTypeId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var specialtyId = Guid.NewGuid();
        db.Set<Organization>().Items.Add(new Organization { Id = organizationId, Name = "ООО «Тест»", Inn = "3906123455" });
        db.Set<CollegeSettings>().Items.Add(new CollegeSettings
        {
            Id = Guid.NewGuid(), FullName = "Техникум", ShortName = "Техникум", City = "Янтарный"
        });
        db.Set<ContractEntity>().Items.Add(new ContractEntity
        {
            Id = contractId,
            OrganizationId = organizationId,
            Number = "12/2026",
            Status = ContractStatus.draft,
            SignDate = new DateOnly(2026, 3, 1),
            ValidFrom = new DateOnly(2026, 9, 1),
            ValidTo = new DateOnly(2027, 8, 31),
            ProgramCode = "09.02.01",
            ProgramName = "Информатика"
        });
        db.Set<ContractPremise>().Items.Add(new ContractPremise
        {
            Id = Guid.NewGuid(), ContractId = contractId, Name = "Зал", Address = "ул. Тестовая, 1", SortOrder = 1
        });
        db.Set<Practice>().Items.Add(new Practice
        {
            Id = practiceId,
            Name = "Практика",
            PracticeTypeId = practiceTypeId,
            GroupId = groupId,
            Course = 3,
            StartDate = new DateOnly(2027, 3, 1),
            EndDate = new DateOnly(2027, 3, 14)
        });
        db.Set<PracticeContract>().Items.Add(new PracticeContract { ContractId = contractId, PracticeId = practiceId });
        db.Set<PracticeType>().Items.Add(new PracticeType { Id = practiceTypeId, Name = "Учебная практика" });
        db.Set<StudentGroup>().Items.Add(new StudentGroup
        {
            Id = groupId, Name = "Группа 1", SpecialtyId = specialtyId, EducationForm = "очная"
        });
        db.Set<Specialty>().Items.Add(new Specialty
        {
            Id = specialtyId, Code = "09.02.01", Name = "Информатика", Qualification = "Специалист"
        });
        var service = new ContractService(db, new FakeCurrentUser(), null!, null!, new FixedTimeProvider(Clock));

        var result = await service.GetPreviewValuesAsync(contractId);
        var values = (Dictionary<string, string>)Value(result, "values")!;
        var components = (IReadOnlyList<Dictionary<string, string>>)Value(result, "components")!;

        values["contract_date"].Should().Be("01.03.2026");
        values["contract_date_long"].Should().Be("1 марта 2026 г.");
        values["contract_valid_from"].Should().Be("01.09.2026");
        values["organization_inn"].Should().Be("3906123455");
        components.Should().ContainSingle();
        components[0]["component_name"].Should().Be("Практика");
        components[0]["component_period"].Should().Be("01.03.2027 – 14.03.2027");
    }

    [Fact]
    public async Task GetCompleteness_CountsStatusesAndListsMissingDocumentCodes()
    {
        var db = new FakeAppDbContext();
        var (_, practiceId, _) = SeedCompleteness(db);
        var service = new DocumentService(db, new FakeCurrentUser(), null!, new FixedTimeProvider(Clock));

        var result = await service.GetCompletenessAsync(practiceId);
        var rows = (System.Collections.IEnumerable)Value(result, "items")!;
        var row = rows.Cast<object>().Single();

        Value(row, "Required").Should().Be(2);
        Value(row, "Accepted").Should().Be(1);
        Value(row, "Submitted").Should().Be(1);
        Value(row, "Returned").Should().Be(1);
        Value(row, "NotUploaded").Should().Be(1);
        Value(row, "Percent").Should().Be(50);
        ((IEnumerable<string>)Value(row, "Missing")!).Should().Equal("otchet");
    }

    [Fact]
    public async Task GetMissing_ReturnsOnlyParticipantsWithNotUploadedDocuments()
    {
        var db = new FakeAppDbContext();
        var (participant, _, _) = SeedCompleteness(db);
        var service = new DocumentService(db, new FakeCurrentUser(), null!, new FixedTimeProvider(Clock));

        var result = await service.GetMissingAsync(new Paging(1, 20));

        result.Total.Should().Be(1);
        Value(result.Items.Single(), "ParticipantId").Should().Be(participant.Id);
    }

    private static (PracticeParticipant Participant, List<PracticeStage> Stages, Guid TeacherId) SeedProgress(FakeAppDbContext db)
    {
        var teacherId = Guid.NewGuid();
        var practice = new Practice
        {
            Id = Guid.NewGuid(),
            Name = "Практика",
            TeacherId = teacherId,
            StartDate = new DateOnly(2027, 3, 1),
            EndDate = new DateOnly(2027, 3, 14)
        };
        var studentId = Guid.NewGuid();
        var participant = new PracticeParticipant
        {
            Id = Guid.NewGuid(),
            PracticeId = practice.Id,
            StudentId = studentId,
            Status = ParticipantStatus.assigned
        };
        var stages = Enumerable.Range(1, 4)
            .Select(i => new PracticeStage
            {
                Id = Guid.NewGuid(), PracticeId = practice.Id, Order = i, Name = "Этап " + i
            }).ToList();
        var participantStages = stages.Select((stage, index) => new ParticipantStage
        {
            Id = Guid.NewGuid(),
            ParticipantId = participant.Id,
            StageId = stage.Id,
            Status = index < 2 ? StageStatus.completed : StageStatus.notStarted,
            CompletedAt = index < 2 ? Clock : null
        }).ToList();
        participant.CurrentStageId = stages[2].Id;

        db.Set<Practice>().Items.Add(practice);
        db.Set<PracticeParticipant>().Items.Add(participant);
        db.Set<PracticeStage>().Items.AddRange(stages);
        db.Set<ParticipantStage>().Items.AddRange(participantStages);
        db.Set<Student>().Items.Add(new Student
        {
            Id = studentId, LastName = "Петров", FirstName = "Сергей", MiddleName = "Андреевич"
        });
        return (participant, stages, teacherId);
    }

    private static (PracticeParticipant Participant, Guid PracticeId, Guid PracticeTypeId) SeedCompleteness(FakeAppDbContext db)
    {
        var practiceTypeId = Guid.NewGuid();
        var practiceId = Guid.NewGuid();
        var participantId = Guid.NewGuid();
        var diaryType = new DocumentType { Id = Guid.NewGuid(), Code = "dnevnik", Name = "Дневник" };
        var reportType = new DocumentType { Id = Guid.NewGuid(), Code = "otchet", Name = "Отчёт" };
        db.Set<Practice>().Items.Add(new Practice
        {
            Id = practiceId, Name = "Практика", PracticeTypeId = practiceTypeId
        });
        db.Set<PracticeParticipant>().Items.Add(new PracticeParticipant
        {
            Id = participantId, PracticeId = practiceId, StudentId = Guid.NewGuid()
        });
        db.Set<PracticeTypeDocumentRequirement>().Items.AddRange(new[]
        {
            new PracticeTypeDocumentRequirement { Id = Guid.NewGuid(), PracticeTypeId = practiceTypeId, DocumentTypeId = diaryType.Id },
            new PracticeTypeDocumentRequirement { Id = Guid.NewGuid(), PracticeTypeId = practiceTypeId, DocumentTypeId = reportType.Id }
        });
        db.Set<DocumentType>().Items.AddRange(new[] { diaryType, reportType });
        db.Set<Document>().Items.AddRange(new[]
        {
            new Document { Id = Guid.NewGuid(), ParticipantId = participantId, DocumentTypeId = diaryType.Id, Name = "Дневник", Status = DocumentStatus.accepted },
            new Document { Id = Guid.NewGuid(), ParticipantId = participantId, DocumentTypeId = Guid.NewGuid(), Name = "Задание", Status = DocumentStatus.submitted },
            new Document { Id = Guid.NewGuid(), ParticipantId = participantId, DocumentTypeId = Guid.NewGuid(), Name = "Аттестация", Status = DocumentStatus.returned },
            new Document { Id = Guid.NewGuid(), ParticipantId = participantId, DocumentTypeId = reportType.Id, Name = "Отчёт", Status = DocumentStatus.notUploaded }
        });
        return (db.Set<PracticeParticipant>().Items.Single(), practiceId, practiceTypeId);
    }

    private static JsonElement ContractBody(Guid organizationId)
        => JsonDocument.Parse($$"""
            {
              "organizationId": "{{organizationId}}",
              "premises": [{ "name": "Зал", "address": "ул. Тестовая, 1" }]
            }
            """).RootElement.Clone();

    private static object? Value(object target, string propertyName)
        => target.GetType().GetProperty(propertyName)?.GetValue(target);
}
