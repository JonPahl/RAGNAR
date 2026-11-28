namespace Ragnar.Tests.Extensions;

/// <summary>
/// Tests for <see cref="QdrantConditionExtensions"/>.
/// </summary>
public sealed class QdrantConditionExtensionsTests
{
    [Fact]
    public void MatchKeywordConstructsValidMustCondition()
    {
        var dummy = new Condition();
        var condition = dummy.MatchKeyword("Category", "Testing");

        Assert.NotNull(condition.Field);
        Assert.Equal("Category", condition.Field.Key);
        Assert.NotNull(condition.Field.Match?.Keyword);
    }

    [Fact]
    public void RangeHandlesPartialBounds()
    {
        var dummy = new Condition();
        var gteCondition = dummy.Range("Score", gte: 50.0, lte: null);
        var lteCondition = dummy.Range("Score", gte: null, lte: 100.0);

        Assert.Equal(50.0, gteCondition.Field!.Range!.Gte);
        Assert.Equal(100.0, lteCondition.Field!.Range!.Lte);
    }

    [Fact]
    public void ExceptKeywordsPopulatesRepeatedStrings()
    {
        var dummy = new Condition();
        var condition = dummy.ExceptKeywords("Category", ["Test", "Tests"]);

        Assert.NotNull(condition.Field.Match?.ExceptKeywords?.Strings);
        Assert.Equal(2, condition.Field.Match.ExceptKeywords.Strings.Count);
    }
}
