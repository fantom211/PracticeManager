using FluentAssertions;
using PracticeManager.Staff.Application.Validation;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class RussianValidatorsTests
{
    [Theory]
    [InlineData("3906123455")]
    [InlineData("500100732259")]
    public void IsInn_AcceptsValidChecksums(string value)
        => RussianValidators.IsInn(value).Should().BeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("3906123456")]
    [InlineData("390612345а")]
    [InlineData("500100732250")]
    [InlineData("12345")]
    public void IsInn_RejectsInvalidValues(string? value)
        => RussianValidators.IsInn(value).Should().BeFalse();

    [Theory]
    [InlineData("390601001")]
    [InlineData("000000000")]
    public void IsKpp_AcceptsNineDigits(string value)
        => RussianValidators.IsKpp(value).Should().BeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("39060100")]
    [InlineData("3906010000")]
    [InlineData("39060100A")]
    public void IsKpp_RejectsInvalidValues(string? value)
        => RussianValidators.IsKpp(value).Should().BeFalse();

    [Theory]
    [InlineData("1153906001235")]
    [InlineData("115390600123451")]
    public void IsOgrn_AcceptsValidChecksums(string value)
        => RussianValidators.IsOgrn(value).Should().BeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("1153906001234")]
    [InlineData("115390600123450")]
    [InlineData("11539060012")]
    [InlineData("1153906001235a")]
    public void IsOgrn_RejectsInvalidValues(string? value)
        => RussianValidators.IsOgrn(value).Should().BeFalse();

    [Fact]
    public void ToDative_DeclinesMaleFullNameByFirstName()
    {
        var result = RussianValidators.ToDative("Петров Сергей Андреевич");

        result.Value.Should().Be("Петровичу Сергею Андреевичу");
        result.Warning.Should().BeFalse();
    }

    [Fact]
    public void ToDative_DeclinesFemaleNameByFirstName()
    {
        var result = RussianValidators.ToDative("Смирнов Анна");

        result.Value.Should().Be("Смирнову Анне");
        result.Warning.Should().BeFalse();
    }

    [Fact]
    public void ToDative_KeepsAlreadyDativeNameWithoutWarning()
    {
        var result = RussianValidators.ToDative("Петровичу Сергею");

        result.Value.Should().Be("Петровичу Сергею");
        result.Warning.Should().BeFalse();
    }

    [Fact]
    public void ToDative_WarnsWhenGenderCannotBeInferred()
    {
        var result = RussianValidators.ToDative("Петров Вадим");

        result.Value.Should().Be("Петрову Вадиму");
        result.Warning.Should().BeTrue();
    }

    [Fact]
    public void ToDative_WarnsWhenNameHasSinglePart()
    {
        var result = RussianValidators.ToDative("Сергей");

        result.Value.Should().Be("Сергей");
        result.Warning.Should().BeTrue();
    }

    [Fact]
    public void ToDative_NormalizesExtraSpaces()
    {
        var result = RussianValidators.ToDative("  Петров   Сергей  ");

        result.Value.Should().Be("Петровичу Сергею");
        result.Warning.Should().BeFalse();
    }
}
