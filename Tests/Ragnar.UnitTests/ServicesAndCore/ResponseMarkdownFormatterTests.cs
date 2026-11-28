// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================

namespace Ragnar.Tests.ServicesAndCore;

/// <summary>Comprehensive tests for formatting RAG responses into Markdown.</summary>
public sealed class ResponseMarkdownFormatterTests
{
    private readonly Mock<IClock> _clockMock = new();
    private readonly ResponseMarkdownFormatter _formatter;

    public ResponseMarkdownFormatterTests()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(new DateTime(2025, 12, 31, 14, 30, 0, DateTimeKind.Unspecified));
        _formatter = new ResponseMarkdownFormatter(_clockMock.Object);
    }

    [Fact]
    public void FormatResponseShouldReturnValidMarkdownStructure()
    {
        // Arrange
        var question = new Question(true, "Test query", "test.cs", QuestionCategory.General);
        var record = new ResponseRecord(question, "AI generated answer text.", "00:01:23");

        // Act
        var result = _formatter.FormatResponse(record);

        // Assert
        Assert.Contains("## Question:", result, StringComparison.InvariantCultureIgnoreCase);
        Assert.Contains("Test query", result, StringComparison.InvariantCultureIgnoreCase);
        Assert.Contains("AI generated answer text.", result, StringComparison.InvariantCultureIgnoreCase);
    }

    [Fact]
    public void FormatResponseNullRecordThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => _formatter.FormatResponse(null!));
    }

    [Fact]
    public void FormatResponseMultiLineAnswerPreservesNewlines()
    {
        // Arrange
        var question = new Question(true, "Q", "f.cs", QuestionCategory.Other);
        var record = new ResponseRecord(question, "Line 1\n\nLine 2\nCode block:\n```\ncode\n```", "");

        // Act
        var result = _formatter.FormatResponse(record);

        // Assert
        Assert.Contains("Line 1\n\nLine 2", result, StringComparison.InvariantCultureIgnoreCase);
        Assert.Contains("```", result, StringComparison.InvariantCultureIgnoreCase);
    }
}
