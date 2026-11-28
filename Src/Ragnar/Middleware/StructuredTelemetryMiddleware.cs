namespace Ragnar.Middleware;

/// <summary> Provides OpenTelemetry tracing capabilities for Ragnar pipeline stages. Wraps each stage execution in an Activity to track duration, status (Ok/Error), and metadata such as context type. </summary>
public sealed class StructuredTelemetryMiddleware(string pipelineName)
{
    private static readonly ActivitySource _source = new("Ragnar.Pipeline", "1.0.0");

    /// <summary>
    /// Invokes the middleware logic for a specific pipeline stage, creating and managing an OpenTelemetry activity.
    /// </summary>
    /// <param name="context">The current context containing metadata about the active stage (e.g., index, total count).</param>
    /// <typeparam name="TContext">The type of data being passed through this specific pipeline step.</typeparam>
    public async Task Invoke<TContext>(StageExecutionContext<TContext> context, Func<Task> next, CancellationToken cancellationToken)
        where TContext : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        Guard.Against.Null(next);
        Guard.Against.Null(context);

        using var activity = _source.StartActivity(context.Stage.Name);

        if (activity is not null)
        {
            // Attach pipeline and stage metadata to the trace span.
            activity.SetTag("pipeline.name", pipelineName);
            activity.SetTag("stage.index", context.StageIndex + 1);
            activity.SetTag("stage.total", context.StageTotal);
            activity.SetTag("context.type", typeof(TContext).Name);
        }

        try
        {
            await next().ConfigureAwait(false);

            // Mark the span as successful.
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Record exception details and mark status before re-throwing to preserve stack trace context for telemetry systems like Jaeger or Zipkin.
            activity?.AddException(ex);

            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

            throw;
        }
    }
}
