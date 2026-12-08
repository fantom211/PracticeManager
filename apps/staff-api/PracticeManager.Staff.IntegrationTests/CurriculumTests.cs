using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class CurriculumTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task Admin_CreatesPracticeFromCurriculumRow()
    {
        using var rowsResponse = await GetAsync($"/api/v1/curriculum-plans/{TestData.SidText(201)}/practices?pageSize=100");
        rowsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var rowsDocument = await JsonAsync(rowsResponse);
        var row = rowsDocument.RootElement.GetProperty("items").EnumerateArray().First();
        var rowId = row.GetProperty("id").GetString()!;

        using var response = await PostJsonAsync("/api/v1/practices", PracticeFromRow(TestData.SidText(11), rowId));
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var document = await JsonAsync(response);
        var practice = document.RootElement.GetProperty("practice");
        practice.GetProperty("curriculumPracticeId").GetString().Should().Be(rowId);
        practice.GetProperty("groupId").GetString().Should().Be(TestData.SidText(11));
        practice.GetProperty("teacherId").GetString().Should().Be(TestData.SidText(21));
    }

    [Fact]
    public async Task Admin_CannotCreatePracticeForGroupOutsideCurriculumPlan()
    {
        using var rowsResponse = await GetAsync($"/api/v1/curriculum-plans/{TestData.SidText(201)}/practices?pageSize=100");
        rowsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var rowsDocument = await JsonAsync(rowsResponse);
        var rowId = rowsDocument.RootElement.GetProperty("items").EnumerateArray()
            .First().GetProperty("id").GetString()!;

        using var response = await PostJsonAsync("/api/v1/practices", PracticeFromRow(TestData.SidText(12), rowId));
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task ImportTemplate_PreviewAndConfirm_PersistsRows()
    {
        using var template = await GetAsync("/api/v1/curriculum-plans/import-template");
        template.StatusCode.Should().Be(HttpStatusCode.OK);
        template.Content.Headers.ContentType?.MediaType.Should()
            .Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        var templateBytes = await template.Content.ReadAsByteArrayAsync();
        HasZipSignature(templateBytes).Should().BeTrue();

        Guid planId;
        JsonElement rows;
        using (var form = TestData.CurriculumPreviewForm(templateBytes))
        using (var preview = await PostFormAsync("/api/v1/curriculum-plans/import/preview", form))
        {
            preview.StatusCode.Should().Be(HttpStatusCode.OK);
            using var document = await JsonAsync(preview);
            planId = Guid.Parse(document.RootElement.GetProperty("planId").GetString()!);
            document.RootElement.GetProperty("errors").GetInt32().Should().Be(0);
            document.RootElement.GetProperty("rows").GetArrayLength().Should().BeGreaterThan(0);
            rows = document.RootElement.GetProperty("rows").Clone();
        }

        using var confirmBody = new StringContent(rows.GetRawText(), Encoding.UTF8, "application/json");
        using var confirm = await SendAsync(HttpMethod.Post, $"/api/v1/curriculum-plans/{planId:D}/import/confirm",
            AdminToken, confirmBody);
        confirm.StatusCode.Should().Be(HttpStatusCode.OK);

        using var planResponse = await GetAsync($"/api/v1/curriculum-plans/{planId:D}");
        planResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var planDocument = await JsonAsync(planResponse);
        planDocument.RootElement.GetProperty("rows").GetArrayLength().Should().BeGreaterThan(0);
        planDocument.RootElement.GetProperty("plan").GetProperty("status").GetString().Should().Be("active");
    }

    [Fact]
    public async Task ImportConfirm_WithRowError_IsRejected()
    {
        using var template = await GetAsync("/api/v1/curriculum-plans/import-template");
        template.EnsureSuccessStatusCode();
        var templateBytes = await template.Content.ReadAsByteArrayAsync();

        JsonNode? rows;
        Guid planId;
        using (var form = TestData.CurriculumPreviewForm(templateBytes))
        using (var preview = await PostFormAsync("/api/v1/curriculum-plans/import/preview", form))
        {
            preview.StatusCode.Should().Be(HttpStatusCode.OK);
            using var document = await JsonAsync(preview);
            planId = Guid.Parse(document.RootElement.GetProperty("planId").GetString()!);
            rows = JsonNode.Parse(document.RootElement.GetProperty("rows").GetRawText());
        }

        var array = rows!.AsArray();
        var firstRow = array[0]!.AsObject();
        firstRow["errors"] = new JsonArray(JsonValue.Create("Исправьте наименование практики"));

        using var body = new StringContent(array.ToJsonString(), Encoding.UTF8, "application/json");
        using var confirm = await SendAsync(HttpMethod.Post, $"/api/v1/curriculum-plans/{planId:D}/import/confirm",
            AdminToken, body);
        confirm.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ProblemErrorKeysAsync(confirm)).Should().Contain("row3");
    }

    private static object PracticeFromRow(string groupId, string? curriculumPracticeId = null) => new
    {
        groupId,
        teacherId = TestData.SidText(21),
        practiceTypeId = TestData.SidText(42),
        name = "Производственная практика ПМ.02",
        professionalModule = "ПМ.02 Разработка и сопровождение информационных систем",
        course = 3,
        hours = 144,
        startDate = "2027-03-01",
        endDate = "2027-03-14",
        curriculumPracticeId = curriculumPracticeId ?? Guid.Empty.ToString(),
        academicYear = "2026/2027"
    };
}
