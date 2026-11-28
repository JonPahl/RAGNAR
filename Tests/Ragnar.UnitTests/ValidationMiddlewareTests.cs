// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================

namespace Ragnar.Tests;

public sealed class ValidationMiddlewareTests
{
    [Fact]
    public async Task InvokeCorrectContextPassesThrough()
    {
        var called = false;
        var mw = new ValidationMiddleware<TestPipelineContext>(ctx => true, "Fail");

        await mw.Invoke(
            new StageExecutionContext<TestPipelineContext>(Mock.Of<IPipelineStage<TestPipelineContext>>(), new TestPipelineContext(), 0, 1),
            () => { called = true; return Task.CompletedTask; },
            CancellationToken.None
        );
        Assert.True(called);
    }

    [Fact]
    public async Task InvokeMatchingGenericContextThrowsWhenPredicateFails()
    {
        var stage = new Mock<IPipelineStage<TestPipelineContext>>();
        stage.Setup(s => s.Name).Returns("ValidatedStage");
        var executionContext = new StageExecutionContext<TestPipelineContext>(stage.Object, new TestPipelineContext(), 0, 1);
        var mw = new ValidationMiddleware<StageExecutionContext<TestPipelineContext>>(_ => false, "Precondition failed");
        var nextCalled = false;

        var exception = await Assert.ThrowsAsync<PipelineStageException>(() => mw.Invoke(
            executionContext,
            () => { nextCalled = true; return Task.CompletedTask; },
            CancellationToken.None));

        Assert.Equal("ValidatedStage", exception.StageName);
        Assert.False(nextCalled);
    }
}
