namespace Ragnar.Middleware;

///<summary>Logs a summary of pipeline metrics after the final stage completes.</summary>
public sealed class MetricsSummaryMiddleware(ILogger<MetricsSummaryMiddleware> logger)
{
    public async Task Invoke<TContext>(
        StageExecutionContext<TContext> context,
        Func<Task> next,
        CancellationToken cancellationToken)
        where TContext : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        Guard.Against.Null(context);
        Guard.Against.Null(next);

        await next().ConfigureAwait(false);

        if (context.StageIndex + 1 != context.StageTotal) return;

        logger.LogInformation(
            "Pipeline summary – {Stages} stage(s), {Failed} failed, total {Total}",
            context.StageTotal, TimeSpan.Zero);
    }
}
