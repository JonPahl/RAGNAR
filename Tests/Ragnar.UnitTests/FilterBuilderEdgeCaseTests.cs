namespace Ragnar.Tests;

public class FilterBuilderEdgeCaseTests
{
    private readonly QdrantFilterBuilder _sut;

    public FilterBuilderEdgeCaseTests()
    {
        _sut = new QdrantFilterBuilder();
    }

    [Fact]
    public void AddRangeShouldThrowWhenBothGteAndLteAreNull()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() => _sut.AddRange("Field"));
        Assert.Contains("at least one", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AddExclusionRangeShouldThrowWhenBothBoundsAreNull()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _sut.AddMustNotRange("Field"));
    }

    [Fact]
    public void AddRangeWithOnlyGteShouldSucceed()
    {
        // Act
        var result = _sut.AddRange("Len", gte: 10.0);

        // Assert
        Assert.Same(_sut, result);
        Assert.False(_sut.IsEmpty);
    }

    [Fact]
    public void AddRangeWithOnlyLteShouldSucceed()
    {
        // Act
        var result = _sut.AddRange("Len", lte: 100.0);

        // Assert
        Assert.Same(_sut, result);
        Assert.False(_sut.IsEmpty);
    }

    [Fact]
    public void BuildWithOnlyMustNotConditionsShouldReturnFilterWithEmptyMust()
    {
        // Arrange
        _sut.AddMustNotMatch("Field", "Value");

        // Act
        var result = _sut.Build();

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.MustNot);
    }

    [Fact]
    public void ChainingMultipleConditionsShouldWork()
    {
        // Act
        var result = _sut
            .AddMustMatch("A", "1")
            .AddMustNotMatch("B", "2")
            .AddRange("C", gte: 1.0, lte: 100.0)
            .AddExceptKeywords("D", "X", "Y")
            .AddMustNotRange("E", gte: 5.0);

        // Assert
        Assert.Same(_sut, result);
        Assert.False(_sut.IsEmpty);

        var filter = _sut.Build();
        Assert.Equal(2, filter.Must.Count);   // A, C
        Assert.Equal(3, filter.MustNot.Count); // B, D, E
        Assert.Equal("A", filter.Must[0].Field.Key);
        Assert.Equal(1.0, filter.Must[1].Field.Range.Gte);
        Assert.Equal(100.0, filter.Must[1].Field.Range.Lte);
        Assert.Equal("D", filter.MustNot[1].Field.Key);
        Assert.Equal(new[] { "X", "Y" }, filter.MustNot[1].Field.Match.ExceptKeywords.Strings);
    }
}
