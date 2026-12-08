using System.Net;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class TeacherScopeTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task Teacher_CannotReadAnotherTeachersPractice_ButAssignedTeacherCan()
    {
        using var forbidden = await GetAsync($"/api/v1/practices/{TestData.SidText(82)}", TeacherToken);
        forbidden.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var allowed = await GetAsync($"/api/v1/practices/{TestData.SidText(82)}", Teacher2Token);
        allowed.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = await JsonAsync(allowed);
        document.RootElement.GetProperty("practice").GetProperty("id").GetString().Should().Be(TestData.SidText(82));

        using var own = await GetAsync($"/api/v1/practices/{TestData.SidText(81)}", TeacherToken);
        own.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Teacher_CannotCreatePracticeOrganizationOrContract()
    {
        using var practice = await PostJsonAsync("/api/v1/practices", new
        {
            groupId = TestData.SidText(11),
            teacherId = TestData.SidText(21),
            practiceTypeId = TestData.SidText(42),
            name = "Запрещённая практика",
            curriculumPracticeId = Guid.Empty.ToString(),
            academicYear = "2026/2027"
        }, TeacherToken);
        practice.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var organization = await PostJsonAsync("/api/v1/organizations", new { name = "Запрещённая организация" }, TeacherToken);
        organization.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var contract = await PostJsonAsync("/api/v1/contracts", new
        {
            organizationId = TestData.SidText(61),
            number = "FORBIDDEN/2027",
            validFrom = "2027-01-01",
            validTo = "2027-12-31"
        }, TeacherToken);
        contract.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Teacher_CannotReviewAnotherTeachersDocument()
    {
        using var response = await PostJsonAsync($"/api/v1/documents/{TestData.SidText(2001011)}/review",
            new { decision = "accept", comment = "Проверено" }, TeacherToken);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
