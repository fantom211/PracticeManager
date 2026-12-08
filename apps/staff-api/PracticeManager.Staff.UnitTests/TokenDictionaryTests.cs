using FluentAssertions;
using PracticeManager.Staff.Application.Tokens;
using Xunit;

namespace PracticeManager.Staff.UnitTests;

public sealed class TokenDictionaryTests
{
    [Fact]
    public void All_ContainsNoDuplicates()
        => TokenDictionary.All.Should().OnlyHaveUniqueItems();

    [Fact]
    public void Blocks_ContainsExactlyComponentAndPremiseBlocks()
        => TokenDictionary.Blocks.Should().Equal("component_rows", "premises_rows");

    [Fact]
    public void All_ContainsEveryTokenUsedByBlocks()
    {
        TokenDictionary.All.Should().Contain(TokenDictionary.ComponentTokens);
        TokenDictionary.All.Should().Contain(TokenDictionary.PremiseTokens);
    }

    [Fact]
    public void ComponentAndPremiseTokens_AreDisjoint()
        => TokenDictionary.ComponentTokens.Intersect(TokenDictionary.PremiseTokens).Should().BeEmpty();
}
