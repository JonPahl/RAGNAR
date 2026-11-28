// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================

namespace Ragnar.Tests;

public sealed class MarkdownFileParserTests : IDisposable
{
    private readonly Mock<ILogger<MarkdownFileParser>> _loggerMock = new();
    private readonly Mock<IOptions<RagnarConfig>> _configMock = new();
    private readonly MarkdownFileParser _parser;

    public MarkdownFileParserTests()
    {
        var cfg = new RagnarConfig
        {
            ApplicationOptions = new() { SourceDirectory = "", VectorStoreName = "" },
            GenerationOptions = new(),
            EmbeddingOptions = new() { Host = new Uri("http://localhost"), EmbeddingModel = "m", Timeout = TimeSpan.FromSeconds(10), Dimension = 768, BatchSize = 16 },
            FileLoadOptions = new(),
            OllamaOptions = new() { Host = new Uri("http://localhost"), LlmModel = "m", Timeout = TimeSpan.FromSeconds(30) }
        };
        _configMock.Setup(c => c.Value).Returns(cfg);
        _parser = new MarkdownFileParser(_configMock.Object, _loggerMock.Object);
    }

    public void Dispose() => GC.SuppressFinalize(this);

    [Fact]
    public async Task ParseAsyncValidMarkdownReturnsMultipleCodeDocuments()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        await File.WriteAllTextAsync(tempFile, "# Header\n\nPara 1 text.\n\nPara 2 more text.", TestContext.Current.CancellationToken);

        // Act
        var docs = await _parser.ParseAsync(tempFile, CancellationToken.None);
        var docList = docs.ToList();

        // Assert
        var doc = Assert.Single(docList);
        Assert.Equal(tempFile, doc.FileName);
        Assert.Equal("Summary", doc.ElementType);
        Assert.Contains("Header", doc.Code, StringComparison.Ordinal);
        Assert.Contains("Para 1 text.", doc.Code, StringComparison.Ordinal);
        Assert.Contains("Para 2 more text.", doc.Code, StringComparison.Ordinal);
        Assert.Empty(doc.Comment);

        File.Delete(tempFile);
    }

    [Fact]
    public async Task ParseAsyncEmptyFileReturnsEmptyOrSingleDocument()
    {
        var tempFile = Path.GetTempFileName();
        await File.WriteAllTextAsync(tempFile, "", CancellationToken.None);

        var docs = await _parser.ParseAsync(tempFile, CancellationToken.None);
        Assert.Empty(docs);
        File.Delete(tempFile);
    }

    [Fact]
    public async Task ParseAsyncCancelledTokenThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _parser.ParseAsync("nonexistent.md", cts.Token));
    }
}
