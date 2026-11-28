namespace Ragnar.Tests.Stages;

public sealed class UpsertStageTests
{
    private readonly Mock<IVectorStoreWriter> _writerMock = new();
    private readonly Mock<ILogger<UpsertStage>> _loggerMock = new();
    private readonly Mock<IOptions<RagnarConfig>> _optionsMock = new();
    private readonly Mock<IOutputWriter> _outputWriterMock = new();
    private readonly UpsertStage _sut;

    public UpsertStageTests()
    {
        var config = new RagnarConfig
        {
            GenerationOptions = new GenerationOptions(),
            OllamaOptions = new OllamaOptions() { Host = new Uri("http://localhost"), LlmModel = "", Timeout = TimeSpan.FromDays(1) },
            FileLoadOptions = new FileLoadOptions(),
            ApplicationOptions = new() { SourceDirectory = "", VectorStoreName = "" },
            EmbeddingOptions = new EmbeddingOptions
            {
                Host = new Uri("http://localhost"),
                EmbeddingModel = "test",
                Timeout = TimeSpan.FromSeconds(30),
                Dimension = 768,
                BatchSize = 2
            }
        };
        _optionsMock.Setup(o => o.Value).Returns(config);
        _sut = new(_writerMock.Object, _loggerMock.Object, _optionsMock.Object, _outputWriterMock.Object);
    }

    [Fact]
    public void ShouldRunShouldReturnTrueWhenDocumentsExist()
    {
        var ctx = new EmbeddingContext { Documents = [new CodeDocument() { Code = "", Comment = "", CommentLength = 0, ElementName = "", ElementType = "", FileName = "", FilePath = "" }] };
        Assert.True(_sut.ShouldRun(ctx));
    }

    [Fact]
    public async Task ExecuteAsyncShouldUpsertInBatches()
    {
        // Arrange
        var docs = Enumerable.Range(1, 5).Select(i => new CodeDocument
        {
            FileName = $"f{i}.cs",
            FilePath = $"/path/f{i}.cs",
            ElementType = "Class",
            ElementName = $"Class{i}",
            Code = $"public class Class{i} {{}}",
            Comment = "",
            CommentLength = 0,
            Category = "Core"
        }).ToArray();
        var ctx = new EmbeddingContext { Documents = [.. docs] };
        _writerMock.Setup(w => w.UpsertBatchAsync(It.IsAny<IEnumerable<CodeDocument>>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new UpdateResult { Status = UpdateStatus.Completed });

        // Act
        await _sut.ExecuteAsync(ctx, CancellationToken.None);

        // Assert
        _writerMock.Verify(w => w.UpsertBatchAsync(It.Is<IEnumerable<CodeDocument>>(d => d.Count() <= 2), It.IsAny<CancellationToken>()), Times.AtLeastOnce());
    }

    [Fact]
    public async Task ExecuteAsyncShouldHandleCancellationDuringLoop()
    {
        // Arrange
        var docs = new List<CodeDocument> { new() { Code = "", Comment = "", CommentLength = 0, ElementName = "", ElementType = "", FileName = "", FilePath = "" }, new() { Code = "", Comment = "", CommentLength = 0, ElementName = "", ElementType = "", FileName = "", FilePath = "" } };
        var ctx = new EmbeddingContext { Documents = [.. docs] };
        using var cts = new CancellationTokenSource();

        // Act & Assert
        _writerMock.Setup(w => w.UpsertBatchAsync(It.IsAny<IEnumerable<CodeDocument>>(), It.Is<CancellationToken>(t => t == cts.Token)))
                   .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.ExecuteAsync(ctx, cts.Token));
    }
}
