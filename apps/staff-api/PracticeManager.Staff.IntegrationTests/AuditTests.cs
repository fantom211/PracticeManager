using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class AuditTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task AuditLogs_AreAdminOnly()
    {
        using var admin = await GetAsync("/api/v1/audit-logs", AdminToken);
        admin.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = await JsonAsync(admin);
        document.RootElement.GetProperty("items").ValueKind.Should().Be(JsonValueKind.Array);

        using var teacher = await GetAsync("/api/v1/audit-logs", TeacherToken);
        teacher.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var anonymous = await SendAsync(HttpMethod.Get, "/api/v1/audit-logs", null);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SuccessfulMutation_WritesAudit_ButRejectedMutationDoesNot()
    {
        using var before = await GetAsync("/api/v1/audit-logs");
        before.StatusCode.Should().Be(HttpStatusCode.OK);
        var beforeTotal = await TotalAsync(before);

        using var patch = await PatchJsonAsync($"/api/v1/participants/{TestData.SidText(81201)}",
            new { externalSupervisorName = "Аудитор теста " + Guid.NewGuid().ToString("N") });
        patch.StatusCode.Should().Be(HttpStatusCode.OK);

        using var afterMutation = await GetAsync("/api/v1/audit-logs");
        afterMutation.StatusCode.Should().Be(HttpStatusCode.OK);
        var afterMutationTotal = await TotalAsync(afterMutation);
        afterMutationTotal.Should().BeGreaterThanOrEqualTo(beforeTotal + 1);

        using var rejected = await PostJsonAsync("/api/v1/contracts", new
        {
            organizationId = TestData.SidText(61),
            number = "AUDIT-FORBIDDEN/2027",
            validFrom = "2027-01-01",
            validTo = "2027-12-31"
        }, TeacherToken);
        rejected.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var afterRejection = await GetAsync("/api/v1/audit-logs");
        afterRejection.StatusCode.Should().Be(HttpStatusCode.OK);
        (await TotalAsync(afterRejection)).Should().Be(afterMutationTotal);
    }
}
