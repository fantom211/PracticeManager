using System.Net;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class AssessmentTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task UpsertTwice_ReplacesTheSingleAssessmentRow()
    {
        var participant = TestData.SidText(81201);
        var endpoint = $"/api/v1/participants/{participant}/assessment";

        using var first = await PutJsonAsync(endpoint, new
        {
            grade = "4",
            result = "passed",
            comment = "Практика пройдена",
            assessedAt = "2027-04-18"
        });
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(first))
            document.RootElement.GetProperty("grade").GetString().Should().Be("4");

        using var getFirst = await GetAsync(endpoint);
        getFirst.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(getFirst))
            document.RootElement.GetProperty("grade").GetString().Should().Be("4");

        using var second = await PutJsonAsync(endpoint, new
        {
            grade = "3",
            result = "passed",
            comment = "Оценка пересмотрена",
            assessedAt = "2027-04-19"
        });
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(second))
            document.RootElement.GetProperty("grade").GetString().Should().Be("3");

        using var getSecond = await GetAsync(endpoint);
        getSecond.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(getSecond))
            document.RootElement.GetProperty("grade").GetString().Should().Be("3");

        using var list = await GetAsync($"/api/v1/assessments?participantId={participant}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);
        using var listDocument = await JsonAsync(list);
        listDocument.RootElement.GetProperty("total").GetInt32().Should().Be(1);
        listDocument.RootElement.GetProperty("items")[0].GetProperty("grade").GetString().Should().Be("3");
    }

    [Fact]
    public async Task ContradictoryOrInvalidAssessment_IsRejected()
    {
        var endpoint = $"/api/v1/participants/{TestData.SidText(81201)}/assessment";

        using var passedWithTwo = await PutJsonAsync(endpoint, new
        {
            grade = "2", result = "passed", comment = "Проверка", assessedAt = "2027-04-18"
        });
        passedWithTwo.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        using var failedWithFive = await PutJsonAsync(endpoint, new
        {
            grade = "5", result = "failed", comment = "Проверка", assessedAt = "2027-04-18"
        });
        failedWithFive.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        using var invalidGrade = await PutJsonAsync(endpoint, new
        {
            grade = "6", result = "passed", comment = "Проверка", assessedAt = "2027-04-18"
        });
        invalidGrade.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var invalidResult = await PutJsonAsync(endpoint, new
        {
            grade = "3", result = "unknown", comment = "Проверка", assessedAt = "2027-04-18"
        });
        invalidResult.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
