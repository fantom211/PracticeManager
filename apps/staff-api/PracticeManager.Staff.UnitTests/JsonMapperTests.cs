using System.Text.Json;
using FluentAssertions;
using PracticeManager.Staff.Application.Abstractions;
using PracticeManager.Staff.Application.Json;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class JsonMapperTests
{
    private sealed class Target
    {
        public string? Name { get; set; }
        public int Count { get; set; }
        public bool IsActive { get; set; }
        public DateOnly StartsOn { get; set; }
        public Guid OrganizationId { get; set; }
        public Guid LockedId { get; set; }
    }

    [Fact]
    public void Apply_MapsCamelCaseValuesAndHonoursSkipList()
    {
        using var document = JsonDocument.Parse(
            "{\"name\":\"Практика\",\"count\":3,\"isActive\":true,\"startsOn\":\"2027-03-12\",\"organizationId\":\"00000000-0000-0000-0000-000000000061\",\"lockedId\":\"00000000-0000-0000-0000-000000000099\"}");
        var target = new Target();

        JsonMapper.Apply(document.RootElement, target, nameof(Target.LockedId));

        target.Name.Should().Be("Практика");
        target.Count.Should().Be(3);
        target.IsActive.Should().BeTrue();
        target.StartsOn.Should().Be(new DateOnly(2027, 3, 12));
        target.OrganizationId.Should().Be(Guid.Parse("00000000-0000-0000-0000-000000000061"));
        target.LockedId.Should().Be(Guid.Empty);
    }

    [Fact]
    public void Apply_RejectsNonObjectBody()
    {
        using var document = JsonDocument.Parse("[]");

        var act = () => JsonMapper.Apply(document.RootElement, new Target());

        act.Should().Throw<ServiceException>().Where(e => e.StatusCode == 400);
    }

    [Fact]
    public void RequiredString_ThrowsWhenMissingAndOptionalString_ReturnsNull()
    {
        using var document = JsonDocument.Parse("{\"present\":\"value\"}");

        JsonMapper.String(document.RootElement, "present").Should().Be("value");
        JsonMapper.OptionalString(document.RootElement, "missing").Should().BeNull();

        var act = () => JsonMapper.String(document.RootElement, "missing");
        act.Should().Throw<ServiceException>().Where(e => e.StatusCode == 400);
    }

    [Fact]
    public void GuidList_ParsesArrayAndRejectsInvalidValue()
    {
        using var valid = JsonDocument.Parse("{\"ids\":[\"00000000-0000-0000-0000-000000000001\",\"00000000-0000-0000-0000-000000000002\"]}");
        using var invalid = JsonDocument.Parse("{\"ids\":[\"not-a-guid\"]}");

        JsonMapper.GuidList(valid.RootElement, "ids").Should().HaveCount(2);

        var act = () => JsonMapper.GuidList(invalid.RootElement, "ids");
        act.Should().Throw<ServiceException>().Where(e => e.StatusCode == 400);
    }
}
