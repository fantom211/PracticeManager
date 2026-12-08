using System.Net;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class PracticeTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task AddingStudentFromWrongGroup_ReturnsUnprocessableWithStudentIds()
    {
        using var response = await PostJsonAsync($"/api/v1/practices/{TestData.SidText(83)}/participants", new
        {
            studentIds = new[] { TestData.SidText(71) },
            organizationId = TestData.SidText(61)
        });
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ProblemErrorKeysAsync(response)).Should().Contain("studentIds");
    }

    [Fact]
    public async Task AddingDuplicateParticipant_ReturnsConflict()
    {
        using var response = await PostJsonAsync($"/api/v1/practices/{TestData.SidText(83)}/participants", new
        {
            studentIds = new[] { TestData.SidText(76) },
            organizationId = Guid.Empty.ToString()
        });
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task AddingParticipantToCompletedPractice_ReturnsConflict()
    {
        using var response = await PostJsonAsync($"/api/v1/practices/{TestData.SidText(82)}/participants", new
        {
            studentIds = new[] { TestData.SidText(71) },
            organizationId = Guid.Empty.ToString()
        });
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task InvalidStatusValue_ReturnsBadRequest()
    {
        using var response = await PostJsonAsync($"/api/v1/practices/{TestData.SidText(83)}/status",
            new { status = "no-such-status" });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ActivatingPracticeWithoutTeacher_ReturnsUnprocessable()
    {
        using var create = await PostJsonAsync("/api/v1/practices", new
        {
            groupId = TestData.SidText(12),
            practiceTypeId = TestData.SidText(42),
            name = "Практика без преподавателя",
            professionalModule = "ПМ.02",
            course = 2,
            hours = 72,
            startDate = "2027-05-10",
            endDate = "2027-05-21",
            curriculumPracticeId = Guid.Empty.ToString(),
            academicYear = "2026/2027"
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        Guid practiceId;
        using (var document = await JsonAsync(create))
            practiceId = Guid.Parse(document.RootElement.GetProperty("practice").GetProperty("id").GetString()!);

        using var planned = await PostJsonAsync($"/api/v1/practices/{practiceId:D}/status", new { status = "planned" });
        planned.StatusCode.Should().Be(HttpStatusCode.OK);

        using var active = await PostJsonAsync($"/api/v1/practices/{practiceId:D}/status", new { status = "active" });
        active.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Admin_AddsStageWithPlannedDates()
    {
        using var existing = await GetAsync($"/api/v1/practices/{TestData.SidText(83)}/stages");
        existing.StatusCode.Should().Be(HttpStatusCode.OK);
        using var existingDocument = await JsonAsync(existing);
        var nextOrder = existingDocument.RootElement.EnumerateArray()
            .Select(item => item.GetProperty("order").GetInt32()).DefaultIfEmpty(0).Max() + 1;

        using var create = await PostJsonAsync($"/api/v1/practices/{TestData.SidText(83)}/stages", new
        {
            order = nextOrder,
            name = "Контрольный этап",
            description = "Дополнительная проверка",
            plannedStart = "2027-04-15",
            plannedEnd = "2027-04-18"
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        Guid stageId;
        using (var document = await JsonAsync(create))
            stageId = Guid.Parse(document.RootElement.GetProperty("id").GetString()!);

        using var list = await GetAsync($"/api/v1/practices/{TestData.SidText(83)}/stages");
        list.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document2 = await JsonAsync(list);
        document2.RootElement.EnumerateArray().Select(item => item.GetProperty("id").GetString())
            .Should().Contain(stageId.ToString("D"));
    }

    [Fact]
    public async Task PaginationSortingAndFilters_ReturnStableResults()
    {
        using var practices = await GetAsync("/api/v1/practices?page=1&pageSize=1&sort=name");
        practices.StatusCode.Should().Be(HttpStatusCode.OK);
        using var practiceDocument = await JsonAsync(practices);
        practiceDocument.RootElement.GetProperty("total").GetInt32().Should().BeGreaterThanOrEqualTo(1);
        practiceDocument.RootElement.GetProperty("items").GetArrayLength().Should().Be(1);
        practiceDocument.RootElement.GetProperty("page").GetInt32().Should().Be(1);
        practiceDocument.RootElement.GetProperty("pageSize").GetInt32().Should().Be(1);

        using var specialties = await GetAsync("/api/v1/specialties?search=Информационные");
        specialties.StatusCode.Should().Be(HttpStatusCode.OK);
        using var specialtyDocument = await JsonAsync(specialties);
        specialtyDocument.RootElement.GetProperty("total").GetInt32().Should().BeGreaterThanOrEqualTo(1);
        specialtyDocument.RootElement.GetProperty("items").EnumerateArray()
            .Any(item => item.GetProperty("name").GetString()!.Contains("Информационные", StringComparison.OrdinalIgnoreCase))
            .Should().BeTrue();
    }
}
