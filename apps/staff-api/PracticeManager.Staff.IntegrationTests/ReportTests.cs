using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class ReportTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Theory]
    [InlineData("practices")]
    [InlineData("students")]
    [InlineData("documents")]
    [InlineData("organizations")]
    [InlineData("summary")]
    public async Task ReportKind_ReturnsJsonAndXlsxExport(string kind)
    {
        using var json = await GetAsync($"/api/v1/reports/{kind}");
        json.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = await JsonAsync(json);
        document.RootElement.GetProperty("report").GetString().Should().Be(kind);
        document.RootElement.GetProperty("items").ValueKind.Should().Be(JsonValueKind.Array);

        using var xlsx = await GetAsync($"/api/v1/reports/{kind}/export");
        xlsx.StatusCode.Should().Be(HttpStatusCode.OK);
        xlsx.Content.Headers.ContentType?.MediaType.Should()
            .Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var bytes = await xlsx.Content.ReadAsByteArrayAsync();
        HasZipSignature(bytes).Should().BeTrue();
        bytes.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Reports_RespectTeacherScope()
    {
        using var adminReport = await GetAsync("/api/v1/reports/practices", AdminToken);
        adminReport.StatusCode.Should().Be(HttpStatusCode.OK);
        var adminCount = (await TotalRowsAsync(adminReport));

        using var teacherReport = await GetAsync("/api/v1/reports/practices", TeacherToken);
        teacherReport.StatusCode.Should().Be(HttpStatusCode.OK);
        var teacherCount = await TotalRowsAsync(teacherReport);

        teacherCount.Should().BeGreaterThan(0);
        teacherCount.Should().BeLessThan(adminCount);
    }

    private static async Task<int> TotalRowsAsync(HttpResponseMessage response)
    {
        using var document = await JsonAsync(response);
        return document.RootElement.GetProperty("items").GetArrayLength();
    }
}
