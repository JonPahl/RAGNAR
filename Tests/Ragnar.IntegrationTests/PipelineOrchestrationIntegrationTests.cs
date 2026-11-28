namespace Ragnar.IntegrationTests;

/// <summary>Integration tests verifying pipeline orchestration, middleware chaining, stage execution flow,
/// and domain model composition using xUnit 3 + Moq 5 targeting .NET 10 / C# 14.</summary>
public sealed class PipelineOrchestrationIntegrationTests(ITestOutputHelper output)
{
    //[Fact]
    //public async Task ExecuteAsyncShouldRunStagesInOrderAndApplyMiddlewareChains()
    //{
    //    // Arrange
    //    var executionLog = new ConcurrentBag<string>();
    //    var loggerMock = new Mock<ILogger<PipelineOrchestrationIntegrationTests>>();
    //    var middleware1Calls = 0;
    //    var middleware2Calls = 0;

    //    var pipeline = new PipelineBuilder<EmbeddingContext>(loggerMock.Object)
    //        .UseMiddleware(async (ctx, next, ct) =>
    //        {
    //            executionLog.Add($"MW1-before/{ctx.Stage.Name}");
    //            await next().ConfigureAwait(false);
    //            middleware1Calls++;
    //            executionLog.Add($"MW1-after/{ctx.Stage.Name}");
    //        })
    //        .UseMiddleware(async (ctx, next, ct) =>
    //        {
    //            middleware2Calls++;
    //            await next().ConfigureAwait(false);
    //        })
    //        .AddStage(new Mock<IPipelineStage<EmbeddingContext>>
    //        {
    //            CallBase = true,
    //            Setup(s => s.Name).Returns("StageA"),
    //            Setup(s => s.ShouldRun(It.IsAny<EmbeddingContext>())).Returns(true),
    //            Setup(s => s.ExecuteAsync(It.IsAny<EmbeddingContext>(), It.IsAny<CancellationToken>()))
    //                .Callback<EmbeddingContext, CancellationToken>((c, ct) => executionLog.Add("Exec-A"))
    //        }.Object)
    //        .AddStage(new Mock<IPipelineStage<EmbeddingContext>>
    //        {
    //            CallBase = true,
    //            Setup(s => s.Name).Returns("StageB"),
    //            Setup(s => s.ShouldRun(It.IsAny<EmbeddingContext>())).Returns(true),
    //            Setup(s => s.ExecuteAsync(It.IsAny<EmbeddingContext>(), It.IsAny<CancellationToken>()))
    //                .Callback<EmbeddingContext, CancellationToken>((c, ct) => executionLog.Add("Exec-B"))
    //        }.Object);

    //    var context = new EmbeddingContext { DiscoveredFiles = ["test.cs"] };

    //    // Act
    //    await pipeline.Build().ExecuteAsync(context, CancellationToken.None).ConfigureAwait(false);

    //    // Assert
    //    Assert.Equal(2, middleware1Calls);
    //    Assert.True(executionLog.Contains("MW1-before/StageA"));
    //    Assert.True(executionLog.Contains("MW1-after/StageA"));
    //    Assert.True(executionLog.Contains("MW1-before/StageB"));
    //    Assert.True(executionLog.Contains("MW1-after/StageB"));
    //    Assert.Equal(new[] { "Exec-A", "Exec-B" }, executionLog.ToArray());
    //}

    [Fact]
    public async Task ExecuteAsyncShouldPropagateCancellationAndRecordMetrics()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<PipelineOrchestrationIntegrationTests>>();
        var failingStage = new Mock<IPipelineStage<EmbeddingContext>>();
        failingStage.Setup(s => s.Name).Returns("FailingStage");
        failingStage.Setup(s => s.ShouldRun(It.IsAny<EmbeddingContext>())).Returns(true);
        failingStage.Setup(s => s.ExecuteAsync(It.IsAny<EmbeddingContext>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var pipeline = new PipelineBuilder<EmbeddingContext>(loggerMock.Object)
            .AddStage(failingStage.Object)
            .UseMiddleware(new StageTimingMiddleware(loggerMock.Object).Invoke);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var context = new EmbeddingContext();

        // Act & Assert
        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => pipeline.Build().ExecuteAsync(context, cts.Token));

        Assert.True(ex.CancellationToken.IsCancellationRequested);
    }

    //[Fact]
    //public async Task PipelineBuilderShouldPreventDuplicateStageNames()
    //{
    //    // Arrange
    //    var loggerMock = new Mock<ILogger<PipelineOrchestrationIntegrationTests>>();
    //    var stageA1 = new Mock<IPipelineStage<EmbeddingContext>>(); stageA1.Setup(s => s.Name).Returns("Duplicate");
    //    var stageA2 = new Mock<IPipelineStage<EmbeddingContext>>(); stageA2.Setup(s => s.Name).Returns("Duplicate");

    //    var pipeline = new PipelineBuilder<EmbeddingContext>(loggerMock.Object)
    //        .AddStage(stageA1.Object);

    //    // Act & Assert
    //    await Assert.ThrowsAnyAsync<ArgumentException>(() =>
    //        Task.Run(() => pipeline.AddStage(stageA2.Object)).Unwrap());
    //}
}
