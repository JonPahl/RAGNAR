// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================
namespace Ragnar.Tests;

/// <summary>Tests for loading and filtering question catalogs.</summary>
public sealed class DefaultQuestionCatalogLoaderTests
{
    private readonly Mock<ILogger<DefaultQuestionCatalogLoader>> _loggerMock = new();
    private readonly Mock<IOutputWriter> _writerMock = new();
    private readonly DefaultQuestionCatalogLoader _loader;

    public DefaultQuestionCatalogLoaderTests() => _loader = new(_loggerMock.Object, _writerMock.Object);

    [Fact]
    public void LoadBuiltInQuestionsReturnsNonEmptyCollection()
    {
        var questions = _loader.LoadBuiltInQuestions();
        Assert.NotEmpty(questions);
        Assert.Contains(questions, q => q.Category == QuestionCategory.XML);
    }

    [Fact]
    public void LoadQuestionsWithCategoriesFiltersCorrectly()
    {
        var cats = new HashSet<QuestionCategory> { QuestionCategory.XML };
        var questions = _loader.LoadQuestions(true, cats);

        Assert.All(questions, q => Assert.True(q.IsEnabled));
        Assert.All(questions, q => Assert.Equal(QuestionCategory.XML, q.Category));
    }

    [Fact]
    public void LoadQuestionsNullCategoriesReturnsAllEnabled()
    {
        var questions = _loader.LoadQuestions(true, null);
        Assert.NotNull(questions);
        // Default built-ins are enabled in the loader logic shown
        Assert.NotEmpty(questions);
    }

    [Fact]
    public void ParseCategoriesOrDefaultEmptyInputReturnsAllCategories()
    {
        var result = _loader.ParseCategoriesOrDefault(null);
        Assert.NotNull(result);
        Assert.True(result.Count > 0);
    }
}
