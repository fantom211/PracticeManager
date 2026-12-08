using System.Net;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class TaskTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task IndividualTask_CreatePatchAndReview()
    {
        using var create = await PostJsonAsync("/api/v1/tasks", new
        {
            participantId = TestData.SidText(81201),
            title = "Изучить нормативную документацию",
            description = "Подготовить конспект",
            deadline = "2027-04-10",
            teacherComment = "Дедлайн фиксированный",
            practiceId = TestData.SidText(83),
            isGroup = false
        }, TeacherToken);
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        Guid taskId;
        using (var document = await JsonAsync(create))
        {
            document.RootElement.GetProperty("title").GetString().Should().Be("Изучить нормативную документацию");
            taskId = Guid.Parse(document.RootElement.GetProperty("id").GetString()!);
        }

        using var get = await GetAsync($"/api/v1/tasks/{taskId:D}", TeacherToken);
        get.StatusCode.Should().Be(HttpStatusCode.OK);

        using var patch = await PatchJsonAsync($"/api/v1/tasks/{taskId:D}", new
        {
            title = "Изучить обновлённую документацию",
            description = "Подготовить развёрнутый конспект",
            deadline = "2027-04-12",
            teacherComment = "Уточнено преподавателем"
        }, TeacherToken);
        patch.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(patch))
            document.RootElement.GetProperty("title").GetString().Should().Be("Изучить обновлённую документацию");

        using var missingComment = await PostJsonAsync($"/api/v1/tasks/{taskId:D}/review",
            new { decision = "return", comment = " " }, TeacherToken);
        missingComment.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var returned = await PostJsonAsync($"/api/v1/tasks/{taskId:D}/review",
            new { decision = "return", comment = "Доработать конспект" }, TeacherToken);
        returned.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(returned))
            document.RootElement.GetProperty("status").GetString().Should().Be("returned");

        using var accepted = await PostJsonAsync($"/api/v1/tasks/{taskId:D}/review",
            new { decision = "accept", comment = "Принято" }, TeacherToken);
        accepted.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(accepted))
            document.RootElement.GetProperty("status").GetString().Should().Be("accepted");
    }

    [Fact]
    public async Task GroupTask_CoversEveryParticipant_AndIsScopedToTeacher()
    {
        using var create = await PostJsonAsync("/api/v1/tasks/group", new
        {
            practiceId = TestData.SidText(83),
            title = "Заполнить дневник практики",
            description = "Ежедневные записи",
            deadline = "2027-04-18",
            teacherComment = "Общее задание"
        }, TeacherToken);
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        Guid taskId;
        using (var document = await JsonAsync(create))
        {
            document.RootElement.GetProperty("count").GetInt32().Should().Be(1);
            taskId = Guid.Parse(document.RootElement.GetProperty("tasks")[0].GetProperty("id").GetString()!);
        }

        using var patch = await PatchJsonAsync($"/api/v1/tasks/{taskId:D}",
            new { title = "Заполнить дневник практики (обновлено)" }, TeacherToken);
        patch.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var document = await JsonAsync(patch))
        {
            document.RootElement.GetProperty("count").GetInt32().Should().Be(1);
            document.RootElement.GetProperty("tasks")[0].GetProperty("title").GetString()
                .Should().Be("Заполнить дневник практики (обновлено)");
        }

        using var accepted = await PostJsonAsync($"/api/v1/tasks/{taskId:D}/review",
            new { decision = "accept", comment = "Все задания приняты" }, TeacherToken);
        accepted.StatusCode.Should().Be(HttpStatusCode.OK);

        using var otherTeacher = await GetAsync($"/api/v1/tasks/{taskId:D}", Teacher2Token);
        otherTeacher.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var list = await GetAsync($"/api/v1/tasks?participantId={TestData.SidText(81201)}", TeacherToken);
        list.StatusCode.Should().Be(HttpStatusCode.OK);
        (await TotalAsync(list)).Should().BeGreaterThanOrEqualTo(1);
    }
}
