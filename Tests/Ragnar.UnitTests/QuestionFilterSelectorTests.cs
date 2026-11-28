// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================

namespace Ragnar.Tests;
/// <summary>Tests for category-based filter strategy resolution.</summary>
public sealed class QuestionFilterSelectorTests
{
    [Fact]
    public void ConstructorWithDuplicateCategoriesThrowsArgumentException()
    {
        var strategyOne = new Mock<IFilterStrategy>();
        strategyOne.Setup(s => s.SupportedCategory).Returns(QuestionCategory.XML);
        var strategyTwo = new Mock<IFilterStrategy>();
        strategyTwo.Setup(s => s.SupportedCategory).Returns(QuestionCategory.XML);

        List<IFilterStrategy> strategies = [strategyOne.Object, strategyTwo.Object];

        Assert.ThrowsAny<ArgumentException>(() => new QuestionFilterSelector(strategies));
    }

    [Fact]
    public void FindFilterUnknownCategoryThrowsNotSupportedException()
    {
        var selector = new QuestionFilterSelector([]);
        Assert.ThrowsAny<NotSupportedException>(() => selector.FindFilter((QuestionCategory)999));
    }

    [Fact]
    public void FindFilterValidCategoryCreatesAndReturnsCorrectStrategyFilter()
    {
        var strategy = new Mock<IFilterStrategy>();
        strategy.Setup(s => s.SupportedCategory).Returns(QuestionCategory.Diagram);
        var expectedFilter = new Filter { Must = { } };
        strategy.Setup(s => s.CreateFilter(It.IsAny<int>())).Returns(expectedFilter);

        var selector = new QuestionFilterSelector([strategy.Object]);
        var result = selector.FindFilter(QuestionCategory.Diagram, 100);

        Assert.Same(expectedFilter, result);
        strategy.Verify(s => s.CreateFilter(100), Times.Once);
    }
}
