namespace Ragnar.Tests.Stages;

public sealed class SummarizationStageTests
{
    private readonly Mock<IResponseSummarizer> _summarizerMock = new();
    private readonly Mock<IOutputWriter> _writerMock = new();
    private readonly SummarizationStage _sut;

    public SummarizationStageTests() => _sut = new(_summarizerMock.Object, _writerMock.Object);

    [Fact]
    public void ShouldRunShouldAlwaysReturnTrue() => Assert.True(_sut.ShouldRun(new QuestionPipelineContext()));

    [Fact]
    public async Task ExecuteAsyncShouldCallSummarizeAndWriteRules()
    {
        // Arrange
        var ctx = new QuestionPipelineContext();

        // Act
        await _sut.ExecuteAsync(ctx, CancellationToken.None);

        // Assert
        _summarizerMock.Verify(s => s.SummarizeAllResponsesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _writerMock.Verify(w => w.WriteRule(), Times.AtLeastOnce);
    }

    [Fact]
    public async Task ExecuteAsyncShouldPropagateCancellation()
    {
        // Arrange
        var ctx = new QuestionPipelineContext();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _summarizerMock.Setup(s => s.SummarizeAllResponsesAsync(cts.Token)).ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.ExecuteAsync(ctx, cts.Token));
    }
}
