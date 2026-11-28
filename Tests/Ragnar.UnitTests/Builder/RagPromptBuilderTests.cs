namespace Ragnar.Tests.Builder;

/// <summary>
/// Tests for <see cref="RagPromptBuilder"/> demonstrating predicate filtering with lambda modifiers.
/// </summary>
public sealed class RagPromptBuilderTests
{
    private readonly Mock<IChatPromptProvider> _promptMock = new();
    private readonly RagPromptBuilder _builder = new();

    [Fact]
    public void WithQuestionUpdatesInternalStateAndReturnsBuilder()
    {
        var q = new Question(true, "What is C#?", "app.cs", QuestionCategory.Refactor);

        var result = _builder.WithQuestion(q);

        Assert.Same(_builder, result);
    }

    [Fact]
    public void BuildProducesFormattedPromptWhenBothContextAndQuestionSet()
    {
        _promptMock.Setup(p => p.System).Returns("You are an AI.");
        var q = new Question(true, "Explain logic", "app.cs", QuestionCategory.Other);

        var result = _builder.WithQuestion(q)
                             .WithContext("class Foo { }")
                             .Build();

        Assert.Contains("Context:", result, StringComparison.InvariantCultureIgnoreCase);
        Assert.Contains("Explain logic", result, StringComparison.InvariantCultureIgnoreCase);
        Assert.Contains("Answer:", result, StringComparison.InvariantCultureIgnoreCase);
    }

    [Fact]
    public void GuardClauseRejectsNullOrWhitespacePrompt()
    {
        var builder = new RagPromptBuilder();

        Assert.Throws<ArgumentNullException>(() => builder.WithQuestion(null!));
        Assert.Throws<ArgumentException>(() => builder.WithQuestion(new Question(true, "  ", "x.cs", QuestionCategory.Other)));
        Assert.Throws<ArgumentException>(() => builder.WithQuestion(new Question(true, "", "x.cs", QuestionCategory.Other)));
    }
}
