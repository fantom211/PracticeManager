using System.Net;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class InfrastructureTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task Ready_ReportsDatabaseAndStorageAreAvailable()
    {
        using var ready = await GetAsync("/ready");
        ready.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = await JsonAsync(ready);
        document.RootElement.GetProperty("status").GetString().Should().Be("ready");
    }

    [Theory]
    [InlineData("/api/v1/specialties")]
    [InlineData("/api/v1/groups")]
    [InlineData("/api/v1/students")]
    [InlineData("/api/v1/teachers")]
    [InlineData("/api/v1/professional-modules")]
    [InlineData("/api/v1/practice-types")]
    [InlineData("/api/v1/document-types")]
    [InlineData("/api/v1/practice-catalog")]
    [InlineData("/api/v1/curriculum-plans")]
    [InlineData("/api/v1/curriculum-plans/00000000-0000-0000-0000-000000000201/practices")]
    [InlineData("/api/v1/practices")]
    [InlineData("/api/v1/practices/00000000-0000-0000-0000-000000000081/stages")]
    [InlineData("/api/v1/practices/00000000-0000-0000-0000-000000000081/participants")]
    [InlineData("/api/v1/contracts")]
    [InlineData("/api/v1/document-templates")]
    [InlineData("/api/v1/documents")]
    [InlineData("/api/v1/documents/completeness")]
    [InlineData("/api/v1/documents/missing")]
    [InlineData("/api/v1/tasks")]
    [InlineData("/api/v1/assessments")]
    [InlineData("/api/v1/dashboard/summary")]
    [InlineData("/api/v1/dashboard/current-practices")]
    [InlineData("/api/v1/dashboard/teacher")]
    [InlineData("/api/v1/dashboard/upcoming-deadlines")]
    [InlineData("/api/v1/settings/college")]
    [InlineData("/api/v1/organizations/without-active-contract")]
    [InlineData("/health")]
    [InlineData("/ready")]
    [InlineData("/swagger/v1/swagger.json")]
    [InlineData("/openapi.json")]
    public async Task DocumentedEndpoint_RespondsOkForAdmin(string path)
    {
        using var response = await GetAsync(path);
        response.StatusCode.Should().Be(HttpStatusCode.OK, path);
    }
}
