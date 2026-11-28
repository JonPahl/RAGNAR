namespace Ragnar.IntegrationTests;

/// <summary>
/// Tests parser routing, markdown formatting pipeline, and path resolution composition.
/// </summary>
public sealed class ParserAndFormatterIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public ParserAndFormatterIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "ragnar_fmt_test_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Fact]
    public async Task CodeParserFactoryShouldRouteToCorrectParserAndFallbackGracefully()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<CodeParserFactory>>();
        var configMock = new Mock<IOptions<RagnarConfig>>();
        var csParserMock = new Mock<IFileParser>();
        csParserMock.Setup(p => p.SupportedExtensions).Returns([".cs"]);
        csParserMock.Setup(p => p.ParseAsync("test.cs", It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var sut = new CodeParserFactory(loggerMock.Object, configMock.Object, [csParserMock.Object]);

        // Act: Known extension
        var csResult = await sut.ParseAsync("test.cs", CancellationToken.None);

        // Assert
        csParserMock.Verify(p => p.ParseAsync("test.cs", It.IsAny<CancellationToken>()), Times.Once);

        //loggerMock.Verify(l => l.LogDebug(It.Is<LogMessage>(m => m.Contains("Dispatching")), null!, It.IsAny<Func<object?, Exception?, string>>()), Times.AtLeastOnce);

        // Act: Unknown extension (should fallback)
        var unknownResult = await sut.ParseAsync("unknown.xyz", CancellationToken.None);

        // Assert
        Assert.NotNull(unknownResult);
    }

    [Fact]
    public async Task PathResolverShouldConstructValidCategoryDirectoryAndEnsureExists()
    {
        // Arrange
        var configMock = new Mock<IOptions<RagnarConfig>>();
        var opts = new RagnarConfig
        {
            GenerationOptions = new(),
            ApplicationOptions = new ApplicationOptions
            {
                SourceDirectory = _tempDir,
                OutputFolder = "Output",
                VectorStoreName = "test"
            },
            EmbeddingOptions = new() { BatchSize = 0, Dimension = 0, EmbeddingModel = "", Host = new Uri("http://localhost"), Timeout = TimeSpan.FromSeconds(5) },
            FileLoadOptions = new(),
            OllamaOptions = new() { Host = new Uri("http//:localhost"), LlmModel = "", Timeout = TimeSpan.FromSeconds(40) }
        };
        configMock.Setup(c => c.Value).Returns(opts);

        var sut = new PathResolver(configMock.Object);

        // Act
        var dir = sut.ResolveResponseDirectory(QuestionCategory.XML);
        sut.EnsureDirectoryExists(dir);

        // Assert
        Assert.StartsWith(_tempDir, dir);
        Assert.EndsWith("XML", dir);
        Assert.True(Directory.Exists(dir));
    }

    [Fact]
    public void ResponseMarkdownFormatterShouldProduceValidStructuredDocument()
    {
        // Arrange
        var clockMock = new Mock<IClock>();
        var fixedDate = new DateTime(2025, 10, 31, 14, 30, 0, DateTimeKind.Unspecified);
        clockMock.Setup(c => c.UtcNow).Returns(fixedDate);

        var formatter = new ResponseMarkdownFormatter(clockMock.Object);
        var q = new Question(true, "Explain pipeline architecture?", "Pipeline.cs", QuestionCategory.Refactor);
        var record = new ResponseRecord(q, "# Architecture\n- Discovery\n- Parsing\n- Embedding\n", "00:01:45");

        // Act
        var md = formatter.FormatResponse(record);

        // Assert
        Assert.Contains("## Question:", md);
        Assert.Contains("Explain pipeline architecture?", md);
        Assert.Contains("2025-10-31 14:30", md, StringComparison.Ordinal);
        Assert.Contains("Method Call Duration: 00:01:45", md);
    }

    [Fact]
    public async Task SummarizeSaveResponseShouldWriteValidMarkdownToFile()
    {
        // Arrange
        var tempFile = Path.Combine(_tempDir, "test.cs");
        File.WriteAllText(tempFile, "// dummy");

        var record = new ResponseRecord(new Question(true, "", ""), "", "");

        var writer = new SummarizeSaveResponse();

        // Act
        var path = await writer.WriteResponseAsync(record, CancellationToken.None);

        // Assert
        Assert.True(File.Exists(path));
        var content = File.ReadAllText(path);
        Assert.StartsWith("# RAG Response Summary", content);
        Assert.Contains("Test", content);
    }
}
