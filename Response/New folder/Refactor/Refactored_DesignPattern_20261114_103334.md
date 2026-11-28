### <span style="color:darkblue;">Refactor</span> Please provide a complete refactored version to help implement design patterns using SOLID principles and keep it as DRY as possible.
> **Date Generated**: 11/14/2026 4:33:34 AM
> ## Question: 
> Please provide a complete refactored version to help implement design patterns using SOLID principles and keep it as DRY as possible.
> **Method Call Duration**: 02:24:51
 ## Response: 
# Refactored Ragnar Codebase — SOLID & DRY

Below is the complete refactored set of files. Key changes are annotated with `// [SOLID]` or `// [DRY]` comments so you can see *why* each change was made.

---

## 1. Shared Infrastructure / Abstractions

### `GuardHelpers.cs`  *(DRY — eliminates repeated `Guard.Against` boilerplate)*

```csharp
namespace Ragnar.Infrastructure;

/// <summary>
/// Centralised null/whitespace guards to avoid repetitive Guard.Against calls.
/// </summary>
public static class GuardHelpers
{
    public static T NotNull<T>([NotNull] T? value, [CallerArgumentExpression("value")] string? name = null)
        where T : class =>
        value ?? throw new ArgumentNullException(name ?? nameof(value));

    public static string NotNullOrWhiteSpace(string? value, [CallerArgumentExpression("value")] string? name = null)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Value must not be null or whitespace.", name ?? nameof(value));
        return value;
    }

    public static void Range<T>(T value, T min, T max, string paramName)
        where T : IComparable<T>
    {
        if (value.CompareTo(min) < 0 || value.CompareTo(max) > 0)
            throw new ArgumentOutOfRangeException(paramName, value, $"Value must be between {min} and {max}.");
    }
}
```

---

### `IStageMetricWriter.cs`  *(ISP — split metric-writing from timing)*

```csharp
namespace Ragnar.Pipeline.Abstractions;

/// <summary>Writes a single stage metric (timing, progress, or both).</summary>
public interface IStageMetricWriter
{
    void Write(StageMetric metric, StageExecutionContext context);
}
```

### `StageMetric.cs` *(unchanged — already a clean record)*

```csharp
namespace Ragnar.Pipeline.Abstractions;

/// <summary>Immutable record capturing per-stage execution metrics.</summary>
/// <example><![CDATA[var m = new StageMetric("Parsing", ts, true, 0, null);]]></example>
public sealed record StageMetric
{
    public string  StageName  { get; init; } = string.Empty;
    public TimeSpan Duration   { get; init; }
    public bool    Success     { get; init; }
    [System.ComponentModel.DataAnnotations.Range(0, 10)]
    public int     RetryCount  { get; init; }
    public string? Error       { get; init; }
}
```

### `StageExecutionContext.cs` *(unchanged)*

```csharp
namespace Ragnar.Pipeline.Abstractions;

/// <summary>Per-stage execution metadata flowing through the middleware chain.</summary>
/// <param name="Stage">The stage being executed.</param>
/// <param name="PipelineContext">Shared pipeline context.</param>
/// <param name="StageIndex">Zero-based position.</param>
/// <param name="StageTotal">Total stages.</param>
public sealed record StageExecutionContext<TContext>(
    IPipelineStage<TContext> Stage,
    TContext                 PipelineContext,
    int                      StageIndex,
    int                      StageTotal)
    where TContext : class
{
    public StageMetric? Metric { get; set; }
}
```

### `IPipelineStage.cs` *(explicit contract)*

```csharp
namespace Ragnar.Pipeline.Abstractions;

/// <summary>A single executable unit within a pipeline.</summary>
public interface IPipelineStage<in TContext>
{
    string              Name        { get; }
    Polly.AsyncRetryPolicy? RetryPolicy { get; }
    bool                ShouldRun(TContext context);
    Task                ExecuteAsync(TContext context, CancellationToken ct);
}
```

### `StageEntry.cs` *(unchanged)*

```csharp
namespace Ragnar.Pipeline.Abstractions;

/// <summary>Holds a stage reference along with its retry configuration.</summary>
public sealed record StageEntry<TContext>(IPipelineStage<TContext> Stage, Polly.AsyncRetryPolicy? Policy = null)
    where TContext : class;
```

---

## 2. Pipeline Middleware (DRY — shared timing extracted)

### `StageMiddlewareBase.cs`  *(DRY — both timing & progress middleware share the stopwatch pattern)*

```csharp
namespace Ragnar.Pipeline.Middleware;

/// <summary>
/// Template method base that starts a stopwatch, invokes <paramref name="next"/>,
/// and hands the elapsed <see cref="StageMetric"/> to <see cref="IStageMetricWriter"/>.
/// Sub-classes override <see cref="OnStart"/> / <see cref="OnSuccess"/> / <see cref="OnFailure"/>
/// to add their own output.
/// </summary>
public abstract class StageMiddlewareBase
{
    protected abstract void OnStart(StageExecutionContext context);
    protected abstract void OnSuccess(StageExecutionContext context, TimeSpan elapsed);
    protected abstract void OnFailure(StageExecutionContext context, Exception ex, TimeSpan elapsed);

    /// <summary>Executes the wrapped stage, recording metrics automatically.</summary>
    public async Task Invoke<TContext>(
        StageExecutionContext<TContext> ctx,
        Func<Task> next,
        CancellationToken ct) where TContext : class
    {
        ct.ThrowIfCancellationRequested();
        GuardHelpers.NotNull(ctx);
        GuardHelpers.NotNull(next);

        OnStart(ctx);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await next().ConfigureAwait(false);
            sw.Stop();
            ctx.Metric = new StageMetric
            {
                StageName  = ctx.Stage.Name,
                Duration   = sw.Elapsed,
                Success    = true,
                RetryCount = 0
            };
            OnSuccess(ctx, sw.Elapsed);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            sw.Stop();
            ctx.Metric = new StageMetric
            {
                StageName  = ctx.Stage.Name,
                Duration   = sw.Elapsed,
                Success    = false,
                RetryCount = 0,
                Error      = "Cancelled"
            };
            OnFailure(ctx, new OperationCanceledException("Stage cancelled.", ct), sw.Elapsed);
            throw;
        }
        catch (Exception ex)
        {
            sw.Stop();
            ctx.Metric = new StageMetric
            {
                StageName  = ctx.Stage.Name,
                Duration   = sw.Elapsed,
                Success    = false,
                RetryCount = 0,
                Error      = ex.Message
            };
            OnFailure(ctx, ex, sw.Elapsed);
            throw;
        }
    }
}
```

### `StageTimingMiddleware.cs`  *(SOLID-S — delegates metric recording; DRY — inherits base)*

```csharp
using Microsoft.Extensions.Logging;

namespace Ragnar.Pipeline.Middleware;

/// <summary>Logs stage timing at Information level.</summary>
/// <example><![CDATA[runner.UseMiddleware(new StageTimingMiddleware(logger).Invoke);]]></example>
public sealed class StageTimingMiddleware : StageMiddlewareBase
{
    private readonly ILogger _logger;

    /// <param name="logger">Any ILogger instance.</param>
    public StageTimingMiddleware(ILogger logger) => _logger = GuardHelpers.NotNull(logger);

    protected override void OnStart(StageExecutionContext context) { /* silent */ }

    protected override void OnSuccess(StageExecutionContext context, TimeSpan elapsed)
        => _logger.LogInformation("Stage [{I}/{T}] {N} → {D}",
            context.StageIndex + 1, context.StageTotal, context.Stage.Name, elapsed);

    protected override void OnFailure(StageExecutionContext context, Exception ex, TimeSpan elapsed)
        => _logger.LogError(ex, "Stage [{I}/{T}] {N} → {D}",
            context.StageIndex + 1, context.StageTotal, context.Stage.Name, elapsed);
}
```

### `ProgressMiddleware.cs`  *(SOLID-S — writes to IOutputWriter only; DRY — inherits base)*

```csharp
namespace Ragnar.Pipeline.Middleware;

/// <summary>Writes per-stage progress lines to an output writer.</summary>
/// <example><![CDATA[runner.UseMiddleware(new ProgressMiddleware(writer).Invoke);]]></example>
public sealed class ProgressMiddleware : StageMiddlewareBase
{
    private readonly IOutputWriter _writer;

    /// <param name="writer">Target output writer.</param>
    public ProgressMiddleware(IOutputWriter writer) => _writer = GuardHelpers.NotNull(writer);

    protected override void OnStart(StageExecutionContext context)
        => _writer.WriteLine($"[{context.StageIndex + 1}/{context.StageTotal}] {context.Stage.Name} … ");

    protected override void OnSuccess(StageExecutionContext context, TimeSpan elapsed)
        => _writer.WriteLine($"✓ {elapsed:hh\\:mm\\:ss}");

    protected override void OnFailure(StageExecutionContext context, Exception ex, TimeSpan elapsed)
        => _writer.WriteLine($"✗ {ex.GetType().Name} after {elapsed:hh\\:mm\\:ss}");
}
```

---

## 3. Pipeline Contexts

### `QuestionPipelineContext.cs` *(ISP — split read-only view from mutation)*

```csharp
using System.Collections.Concurrent;

namespace Ragnar.Pipeline;

/// <summary>Read-only projection of the question pipeline context.</summary>
public sealed record QuestionPipelineSnapshot(
    IReadOnlyList<Question>? Questions,
    IReadOnlyDictionary<Guid, string> Answers,
    IReadOnlyDictionary<Guid, TimeSpan> Timings);

/// <summary>Shared mutable context flowing through the question-execution pipeline.</summary>
/// <example><![CDATA[await runner.ExecuteAsync(new QuestionPipelineContext(), ct);]]></example>
public sealed class QuestionPipelineContext
{
    private IReadOnlyList<Question>? _questions;

    public IReadOnlyList<Question>? Questions => _questions;
    public ConcurrentDictionary<Guid, string>   Answers         { get; } = new();
    public ConcurrentDictionary<Guid, TimeSpan> QuestionTimings { get; } = new();

    /// <summary>Called exclusively by <see cref="QuestionLoadStage"/>.</summary>
    public void SetLoadedQuestions(IReadOnlyList<Question> questions)
        => _questions = GuardHelpers.NotNull(questions);

    /// <summary>Captures an immutable snapshot for consumers that need thread-safe reads.</summary>
    public QuestionPipelineSnapshot Snapshot() => new(
        _questions,
        Answers.ToImmutableDictionary(),
        QuestionTimings.ToImmutableDictionary());
}
```

### `EmbeddingContext.cs`  *(new explicit context — was implicit before)*

```csharp
namespace Ragnar.Pipeline;

/// <summary>Shared context for the embedding pipeline stages.</summary>
public sealed class EmbeddingContext
{
    public IReadOnlyList<CodeDocument>? Documents { get; set; }
    public CollectionInfo?              Collection  { get; set; }
    public List<StageMetric>            Metrics     { get; } = [];
}
```

---

## 4. Configuration & Validation (SOLID-S + DRY)

### `FileLoadOptions.cs`  *(SOLID-S — pure data; behaviour extracted to FileEligibilityEvaluator)*

```csharp
namespace Ragnar.Configuration;

/// <summary>
/// Immutable file-loading filters: allowed extensions, excluded files, and directories.
/// </summary>
/// <example><![CDATA[var o = new FileLoadOptions { AllowedExtensions = [".cs", ".json"] };]]></example>
public sealed record FileLoadOptions
{
    public HashSet<string> AllowedExtensions  { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ExcludedFiles      { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ExcludedDirectories { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns human-readable validation errors (empty list = valid).</summary>
    public List<string> Validate()
    {
        var errors = new List<string>();
        if (AllowedExtensions.Count == 0)
            errors.Add("At least one allowed extension is required.");

        errors.AddRange(AllowedExtensions
            .Where(ext => string.IsNullOrWhiteSpace(ext) || ext.Length <= 1 || ext[0] != '.')
            .Select(ext => $"Invalid extension '{ext}'; must start with '.' and be > 1 char."));

        errors.AddRange(ExcludedFiles
            .Where(f => string.IsNullOrWhiteSpace(f))
            .Select(_ => "ExcludedFiles entries must be non-empty."));

        errors.AddRange(ExcludedDirectories
            .Where(d => string.IsNullOrWhiteSpace(d) || d.Contains('\\') || d.Contains('/'))
            .Select(d => $"ExcludedDirectories entry '{d}' must be a bare folder name."));

        return errors;
    }
}
```

### `FileEligibilityEvaluator.cs`  *(SOLID-S — eligibility logic separated from data)*

```csharp
namespace Ragnar.Infrastructure.FileProcessing;

/// <summary>
/// Strategy that decides whether a file is eligible for processing,
/// based on <see cref="FileLoadOptions"/> filters.
/// </summary>
/// <example><![CDATA[bool ok = evaluator.IsEligible(fileInfo);]]></example>
public sealed class FileEligibilityEvaluator
{
    private readonly FileLoadOptions _options;

    public FileEligibilityEvaluator(FileLoadOptions options)
        => _options = GuardHelpers.NotNull(options);

    /// <summary>Returns <c>true</c> when the file passes all filters.</summary>
    public bool IsEligible(FileInfo file)
    {
        GuardHelpers.NotNull(file);

        // Extension gate
        if (_options.AllowedExtensions.Count > 0 &&
            !_options.AllowedExtensions.Contains(Path.GetExtension(file.Name), StringComparer.OrdinalIgnoreCase))
            return false;

        // Name exclusion
        if (_options.ExcludedFiles.Contains(file.Name, StringComparer.OrdinalIgnoreCase))
            return false;

        // Ancestor-directory exclusion
        if (file.DirectoryName is not null)
        {
            foreach (var segment in file.DirectoryName
                         .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            {
                if (_options.ExcludedDirectories.Contains(segment, StringComparer.OrdinalIgnoreCase))
                    return false;
            }
        }

        return true;
    }
}
```

### `FileDiscoveryService.cs`  *(SOLID-D — now depends on FileEligibilityEvaluator, not raw options)*

```csharp
using Microsoft.Extensions.Options;

namespace Ragnar.Infrastructure.FileProcessing;

/// <summary>Discovers source files in a directory tree using filter criteria.</summary>
/// <example><![CDATA[await foreach(var f in svc.EnumerateFilesAsync(dir, opt, ct)){...}]]></example>
public interface IFileDiscoveryService
{
    IAsyncEnumerable<string> EnumerateFilesAsync(
        string directory,
        IOptions<RagnarConfig> options,
        CancellationToken cancellationToken);
}

/// <summary>
/// Async-enumerable file walker with eligibility filtering.
/// </summary>
public sealed class FileDiscoveryService : IFileDiscoveryService
{
    private readonly ILogger _logger;
    private readonly FileEligibilityEvaluator _evaluator;

    /// <param name="logger">Logging sink.</param>
    /// <param name="evaluator">Eligibility strategy built from <see cref="FileLoadOptions"/>.</param>
    public FileDiscoveryService(ILogger logger, FileEligibilityEvaluator evaluator)
    {
        _logger    = GuardHelpers.NotNull(logger);
        _evaluator = GuardHelpers.NotNull(evaluator);
    }

    public async IAsyncEnumerable<string> EnumerateFilesAsync(
        string directory,
        IOptions<RagnarConfig> options,
        [EnumeratorCancellation] CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        GuardHelpers.NotNullOrWhiteSpace(directory);

        var filter = GuardHelpers.NotNull(options?.Value?.FileLoadOptions);
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException(directory);

        _logger.LogInformation(
            "Discovering files in {Dir} with {Exts} allowed",
            directory, string.Join(", ", filter.AllowedExtensions));

        var found = 0;
        var skipped = 0;

        foreach (var path in Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            var fi = new FileInfo(path);

            if (!_evaluator.IsEligible(fi)) { skipped++; continue; }

            found++;
            _logger.LogDebug("Eligible: {Path}", path);
            yield return path;
            await Task.Yield();
        }

        _logger.LogInformation(
            "Discovery complete: {Found} eligible, {Skipped} excluded", found, skipped);
    }
}
```

### `RagnarConfig.cs` *(aggregating record — keeps existing shape)*

```csharp
namespace Ragnar.Configuration;

public sealed record RagnarConfig
{
    public ApplicationOptions ApplicationOptions { get; init; } = null!;
    public EmbeddingOptions   EmbeddingOptions   { get; init; } = null!;
    public OllamaOptions      OllamaOptions      { get; init; } = null!;
    public FileLoadOptions    FileLoadOptions    { get; init; } = null!;
}
```

### `RagnarConfigValidator.cs` *(unchanged — already follows ISP well via child validators)*

```csharp
using FluentValidation;

namespace Ragnar.Configuration;

public sealed class RagnarConfigValidator : AbstractValidator<RagnarConfig>
{
    public RagnarConfigValidator(
        ApplicationOptionsValidator  appValidator,
        EmbeddingOptionsValidator   embedValidator,
        OllamaOptionsValidator      ollamaValidator)
    {
        RuleFor(x => x.ApplicationOptions).NotNull().WithMessage("ApplicationOptions is required.");
        RuleFor(x => x.EmbeddingOptions).NotNull().WithMessage("EmbeddingOptions is required.");
        RuleFor(x => x.OllamaOptions).NotNull().WithMessage("OllamaOptions is required.");
        RuleFor(x => x.FileLoadOptions).NotNull().WithMessage("FileLoadOptions is required.");
        RuleFor(x => x.ApplicationOptions).SetValidator(appValidator);
        RuleFor(x => x.EmbeddingOptions).SetValidator(embedValidator);
        RuleFor(x => x.OllamaOptions).SetValidator(ollamaValidator);
    }
}
```

### `EmbeddingOptions.cs` *(unchanged — already a clean POCO with validation attributes)*

```csharp
using System.ComponentModel.DataAnnotations;

namespace Ragnar.Configuration;

/// <summary>Embedding service connectivity and behaviour.</summary>
/// <example><![CDATA[var o = new EmbeddingOptions { Host = new Uri("http://localhost") };]]></example>
public sealed record EmbeddingOptions
{
    public required Uri            Host           { get; init; }
    [Length(2, 256, ErrorMessage = "Model name must be 2–256 chars.")]
    public required string         EmbeddingModel { get; init; }
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00", ErrorMessage = "Timeout must be 1 s – 1 h.")]
    public required TimeSpan       Timeout        { get; init; }
    [Range(1, 65536)]
    public required ulong          Dimension      { get; init; }
    [Range(1, 512)]
    public required int            BatchSize      { get; init; }
}
```

### `GenerationOptions.cs`  *(SOLID-S — split LLM params from concurrency)*

```csharp
using System.ComponentModel.DataAnnotations;

namespace Ragnar.Configuration;

/// <summary>Immutable LLM generation parameters.</summary>
/// <example><![CDATA[var o = new LlmGenerationOptions { MaxTokens = 4096 };]]></example>
public sealed record LlmGenerationOptions
{
    [Range(1, 131072, ErrorMessage = "MaxTokens must be 1–131 072.")]
    public int    MaxTokens     { get; init; } = 32_768;

    [Range(1, 262144, ErrorMessage = "ContextWindow must be 1–262 144.")]
    public int    ContextWindow { get; init; } = 65_536;

    [Range(0.0f, 2.0f, ErrorMessage = "Temperature must be 0.0–2.0.")]
    public float  Temperature   { get; init; } = 0.2f;

    [Range(1.0f, 2.0f, ErrorMessage = "RepeatPenalty must be 1.0–2.0.")]
    public float  RepeatPenalty { get; init; } = 1.02f;
}

/// <summary>Concurrency / throughput settings.</summary>
public sealed record ConcurrencyOptions
{
    [Range(1, 64, ErrorMessage = "ThreadCount must be 1–64.")]
    public int ThreadCount { get; init; } = 8;
}

/// <summary>Composite record for backwards compatibility.</summary>
/// <example><![CDATA[var o = new GenerationOptions { MaxTokens = 4096 };]]></example>
public sealed record GenerationOptions
{
    public LlmGenerationOptions Llm       { get; init; } = new();
    public ConcurrencyOptions   Concurrency { get; init; } = new();

    // Convenience forwarding (DRY — callers can still use flat properties)
    [Range(1, 131072)] public int    MaxTokens     { get => Llm.MaxTokens;         init => Llm = Llm with { MaxTokens = value }; }
    [Range(1, 262144)] public int    ContextWindow { get => Llm.ContextWindow;     init => Llm = Llm with { ContextWindow = value }; }
    [Range(0.0f, 2.0f)] public float Temperature    { get => Llm.Temperature;       init => Llm = Llm with { Temperature = value }; }
    [Range(1.0f, 2.0f)] public float RepeatPenalty { get => Llm.RepeatPenalty;     init => Llm = Llm with { RepeatPenalty = value }; }
    [Range(1, 64)]      public int    ThreadCount   { get => Concurrency.ThreadCount; init => Concurrency = Concurrency with { ThreadCount = value }; }
}
```

---

## 5. File Parsing (SOLID-D, OCP)

### `IFileReader.cs`  *(ISP — reading ≠ parsing)*

```csharp
namespace Ragnar.Infrastructure.FileProcessing;

/// <summary>Reads raw file content.</summary>
public interface IFileReader
{
    Task<string> ReadFileAsync(string filePath, CancellationToken ct);
}
```

### `IFileParser.cs`  *(ISP — parsing contract only)*

```csharp
namespace Ragnar.Infrastructure.FileProcessing;

/// <summary>Parses a source file into embeddable code-document segments.</summary>
/// <example><![CDATA[var p = new ParseCSharpFile(logger, chunker);]]></example>
public interface IFileParser
{
    /// <summary>All extensions this parser handles (at least one).</summary>
    IReadOnlyList<string> SupportedExtensions { get; }

    Task<IEnumerable<CodeDocument>> ParseAsync(string filePath, CancellationToken ct);
}
```

### `CodeParserFactory.cs`  *(SOLID-D — no inline `new`; OCP — new parsers register via DI)*

```csharp
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ragnar.Infrastructure.FileProcessing;

/// <summary>
/// Selects the registered <see cref="IFileParser"/> whose supported extensions
/// match the file being parsed. Falls back to a default parser if none match.
/// </summary>
/// <example><![CDATA[var docs = await factory.ParseAsync("app.cs", ct);]]></example>
public sealed class CodeParserFactory : IFileParseFactory
{
    private readonly Dictionary<string, IFileParser> _byExt;
    private readonly IFileParser                      _fallback;
    private readonly ILogger                          _logger;

    /// <param name="logger">Diagnostic logger.</param>
    /// <param name="parsers">All registered parsers (order matters — first match wins per extension).</param>
    /// <param name="fallback">Parser used when no extension match is found (e.g. Markdown).</param>
    public CodeParserFactory(ILogger logger, IEnumerable<IFileParser> parsers, IFileParser fallback)
    {
        _logger   = GuardHelpers.NotNull(logger);
        _fallback = GuardHelpers.NotNull(fallback);

        // Build extension → parser map; a parser may claim multiple extensions.
        var map = new Dictionary<string, IFileParser>(StringComparer.OrdinalIgnoreCase);
        foreach (var parser in parsers)
            foreach (var ext in parser.SupportedExtensions)
                map.TryAdd(ext, parser);

        _byExt = map;
    }

    public async Task<IEnumerable<CodeDocument>> ParseAsync(string file, CancellationToken ct)
    {
        var ext    = Path.GetExtension(file);
        var parser = _byExt.GetValueOrDefault(ext) ?? _fallback;

        _logger.LogDebug("Dispatch '{Ext}' → {Parser}", ext, parser.GetType().Name);
        return await parser.ParseAsync(file, ct).ConfigureAwait(false);
    }
}
```

### `IFileParseFactory.cs` *(contract)*

```csharp
namespace Ragnar.Infrastructure.FileProcessing;

public interface IFileParseFactory
{
    Task<IEnumerable<CodeDocument>> ParseAsync(string file, CancellationToken ct);
}
```

---

## 6. Qdrant Filter Builder (DRY — range logic extracted)

### `QdrantFilterBuilder.cs`

```csharp
using Qdrant.Client.Grpc;
using Qdrant.Client.Models;

namespace Ragnar.VectorStore;

/// <summary>Fluent builder for Qdrant filter expressions.</summary>
/// <example><![CDATA[var f = new QdrantFilterBuilder().AddRange("len", 50).Build();]]></example>
public sealed class QdrantFilterBuilder
{
    private readonly List<Condition> _must    = [];
    private readonly List<Condition> _mustNot = [];
    private readonly List<Condition> _should  = [];

    // ── keyword ──────────────────────────────────────────────────────────
    public QdrantFilterBuilder AddMustMatch(string field, string value)
    {
        GuardHelpers.NotNullOrWhiteSpace(field);
        _must.Add(Conditions.MatchKeyword(field, value));
        return this;
    }

    public QdrantFilterBuilder AddMustNotMatch(string field, string value)
    {
        GuardHelpers.NotNullOrWhiteSpace(field);
        _mustNot.Add(Conditions.MatchKeyword(field, value));
        return this;
    }

    public QdrantFilterBuilder AddShouldMatch(string field, string value)
    {
        GuardHelpers.NotNullOrWhiteSpace(field);
        _should.Add(Conditions.MatchKeyword(field, value));
        return this;
    }

    // ── range (DRY — single helper) ─────────────────────────────────────
    private static Condition BuildRangeCondition(string field, double? gte, double? lte)
    {
        GuardHelpers.NotNullOrWhiteSpace(field);
        if (gte is null && lte is null)
            throw new ArgumentException("At least one of gte or lte must be provided.", nameof(gte));

        var range = new Range();
        if (gte is not null) range.Gte = gte.Value;
        if (lte is not null) range.Lte = lte.Value;
        return new Condition { Field = new FieldCondition { Key = field, Range = range } };
    }

    public QdrantFilterBuilder AddRange(string field, double? gte = null, double? lte = null)
    {
        _must.Add(BuildRangeCondition(field, gte, lte));
        return this;
    }

    public QdrantFilterBuilder AddMustNotRange(string field, double? gte = null, double? lte = null)
    {
        _mustNot.Add(BuildRangeCondition(field, gte, lte));
        return this;
    }

    // ── except-keywords ──────────────────────────────────────────────────
    public QdrantFilterBuilder AddExceptKeywords(string field, params string[] keywords)
        => AddExceptKeywords(field, (IEnumerable<string>)keywords);

    public QdrantFilterBuilder AddExceptKeywords(string field, IEnumerable<string> keywords)
    {
        GuardHelpers.NotNullOrWhiteSpace(field);
        var list = keywords as IReadOnlyCollection<string> ?? [.. keywords];
        if (list.Count == 0) return this;

        _must.Add(new Condition
        {
            Field = new FieldCondition
            {
                Key   = field,
                Match = new Match { ExceptKeywords = new RepeatedStrings { Strings = { list } } }
            }
        });
        return this;
    }

    // ── null checks ──────────────────────────────────────────────────────
    public QdrantFilterBuilder AddIsNull(string field)
    {
        GuardHelpers.NotNullOrWhiteSpace(field);
        _must.Add(new Condition { IsNull = new IsNullCondition { Key = field } });
        return this;
    }

    public QdrantFilterBuilder AddIsNotNull(string field)
    {
        GuardHelpers.NotNullOrWhiteSpace(field);
        _mustNot.Add(new Condition { IsNull = new IsNullCondition { Key = field } });
        return this;
    }

    // ── lifecycle ────────────────────────────────────────────────────────
    public QdrantFilterBuilder Clear()
    {
        _must.Clear(); _mustNot.Clear(); _should.Clear();
        return this;
    }

    public bool IsEmpty => _must.Count == 0 && _mustNot.Count == 0 && _should.Count == 0;

    public Filter Build()
    {
        if (IsEmpty)
            throw new InvalidOperationException("Builder is empty. Add at least one condition.");

        return new Filter
        {
            Must    = { _must    },
            MustNot = { _mustNot },
            Should  = { _should  }
        };
    }

    public bool TryBuild(out Filter? filter)
    {
        if (IsEmpty) { filter = null; return false; }
        filter = Build();
        return true;
    }

    public override string ToString()
        => $"QdrantFilterBuilder[must:{_must.Count} mustNot:{_mustNot.Count} should:{_should.Count}]";
}
```

### `IFilterStrategy.cs` *(OCP — new categories register new strategies without modifying the selector)*

```csharp
using Qdrant.Client.Models;

namespace Ragnar.VectorStore;

public interface IFilterStrategy
{
    QuestionCategory SupportedCategory { get; }
    Filter           CreateFilter(int commentLengthThreshold = 0);
}
```

### `XmlCommentFilterStrategy.cs` *(unchanged in shape — already a clean strategy)*

```csharp
using Microsoft.Extensions.Logging;
using Qdrant.Client.Models;

namespace Ragnar.VectorStore;

/// <summary>Filters XML-comment points by size and category exclusion.</summary>
/// <example><![CDATA[var f = strategy.CreateFilter(50);]]></example>
public sealed class XmlCommentFilterStrategy : IFilterStrategy
{
    private readonly ILogger _logger;

    public XmlCommentFilterStrategy(ILogger logger) => _logger = GuardHelpers.NotNull(logger);

    public QuestionCategory SupportedCategory => QuestionCategory.XML;

    public Filter CreateFilter(int sizeThreshold)
    {
        _logger.LogDebug("XML filter, threshold={T}", sizeThreshold);
        var f = new QdrantFilterBuilder()
            .AddRange("CommentLength", sizeThreshold)
            .AddExceptKeywords("Category", "Test", "Tests", "Testing")
            .Build();
        _logger.LogDebug("XML filter: must={M} mustNot={MN}", f.Must?.Count ?? 0, f.MustNot?.Count ?? 0);
        return f;
    }
}
```

### `QuestionFilterSelector.cs` *(OCP — strategies injected, no `switch`)*

```csharp
using Microsoft.Extensions.Logging;
using Qdrant.Client.Models;

namespace Ragnar.VectorStore;

/// <summary>Looks up the <see cref="IFilterStrategy"/> for a given category.</summary>
/// <example><![CDATA[var f = selector.FindFilter(QuestionCategory.XML, 100);]]></example>
public sealed class QuestionFilterSelector
{
    private readonly Dictionary<QuestionCategory, IFilterStrategy> _strategies;
    private readonly ILogger                                       _logger;

    /// <param name="logger">Diagnostic logger.</param>
    /// <param name="strategies">All registered strategies.</param>
    public QuestionFilterSelector(ILogger logger, IEnumerable<IFilterStrategy> strategies)
    {
        _logger     = GuardHelpers.NotNull(logger);
        _strategies = strategies.ToDictionary(s => s.SupportedCategory);

        // Ensure XML is always available (default).
        if (!_strategies.ContainsKey(QuestionCategory.XML))
            _strategies[QuestionCategory.XML] = new XmlCommentFilterStrategy(logger);
    }

    public Filter FindFilter(QuestionCategory category, int commentLengthThreshold = 0)
    {
        if (!_strategies.TryGetValue(category, out var strategy))
            throw new NotSupportedException(
                $"No IFilterStrategy for '{category}'. Registered: {string.Join(", ", _strategies.Keys)}");

        return strategy.CreateFilter(commentLengthThreshold);
    }
}
```

---

## 7. Fingerprinting (SOLID-S — computation separated from storage)

### `IFileFingerprintStore.cs`  *(ISP — read/write split)*

```csharp
namespace Ragnar.Infrastructure.Fingerprinting;

public interface IFingerprintReader
{
    Task<bool> IsUnchangedAsync(string filePath, string sha256, CancellationToken ct);
}

public interface IFingerprintWriter
{
    Task RecordAsync(string filePath, string sha256, CancellationToken ct);
    Task RemoveAsync(string filePath, CancellationToken ct);
    Task FlushAsync(CancellationToken ct);
}

/// <summary>Combined facade for convenience.</summary>
public interface IFileFingerprintStore : IFingerprintReader, IFingerprintWriter
{
    Task InitializeAsync(CancellationToken ct);
}
```

### `FileFingerprintService.cs`  *(SOLID-S — pure SHA-256 computation, no I/O)*

```csharp
namespace Ragnar.Infrastructure.Fingerprinting;

/// <summary>Computes SHA-256 fingerprints of in-memory content.</summary>
/// <example><![CDATA[string h = service.Hash("hello");]]></example>
public static class FileFingerprintService
{
    /// <summary>Returns the lowercase-hex SHA-256 of <paramref name="content"/>.</summary>
    public static string Hash(string content)
    {
        GuardHelpers.NotNull(content);
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
```

### `JsonFileFingerprintStore.cs`  *(SOLID-S — storage only; DRY — uses FileFingerprintService; SemaphoreSlim for async-safety)*

```csharp
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Ragnar.Infrastructure.Fingerprinting;

/// <summary>JSON-file-backed fingerprint store that survives across runs.</summary>
/// <example><![CDATA[var s = new JsonFileFingerprintStore(log, opts);]]></example>
public sealed class JsonFileFingerprintStore : IFileFingerprintStore
{
    private const int FlushThreshold = 256;

    private readonly ILogger              _logger;
    private readonly IOptions<RagnarConfig> _options;
    private readonly SemaphoreSlim        _gate  = new(1, 1);
    private readonly JsonSerializerOptions _json  = new() { WriteIndented = true };

    private Dictionary<string, string> _fingerprints = [];
    private string                     _filePath     = string.Empty;
    private int                        _dirtyCount;

    /// <param name="logger">Diagnostic logger.</param>
    /// <param name="options">Application config (provides source directory).</param>
    public JsonFileFingerprintStore(ILogger logger, IOptions<RagnarConfig> options)
    {
        _logger  = GuardHelpers.NotNull(logger);
        _options = GuardHelpers.NotNull(options);
    }

    public async Task InitializeAsync(CancellationToken ct)
    {
        var basePath = _options.Value.ApplicationOptions.SourceDirectory;
        Directory.CreateDirectory(basePath);
        _filePath = Path.Combine(basePath, "fingerprints.json");

        if (File.Exists(_filePath))
        {
            var json = await File.ReadAllTextAsync(_filePath, ct).ConfigureAwait(false);
            await _gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                _fingerprints = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
            }
            finally { _gate.Release(); }
            _logger.LogInformation("Loaded {N} fingerprints from {Path}", _fingerprints.Count, _filePath);
        }
        else
        {
            _logger.LogInformation("No fingerprint file at {Path}; starting fresh", _filePath);
        }
    }

    public async Task<bool> IsUnchangedAsync(string filePath, string sha256, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
            return _fingerprints.TryGetValue(filePath, out var stored) && stored == sha256;
        finally { _gate.Release(); }
    }

    public async Task RecordAsync(string filePath, string sha256, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        bool shouldFlush;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            _fingerprints[filePath] = sha256;
            shouldFlush = ++_dirtyCount >= FlushThreshold;
            if (shouldFlush) _dirtyCount = 0;
        }
        finally { _gate.Release(); }

        if (shouldFlush) await PersistAsync(ct).ConfigureAwait(false);
    }

    public async Task FlushAsync(CancellationToken ct)
    {
        bool needed;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            needed    = _dirtyCount > 0;
            _dirtyCount = 0;
        }
        finally { _gate.Release(); }

        if (needed) await PersistAsync(ct).ConfigureAwait(false);
    }

    public async Task RemoveAsync(string filePath, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try { _fingerprints.Remove(filePath); }
        finally { _gate.Release(); }
        await PersistAsync(ct).ConfigureAwait(false);
    }

    private async Task PersistAsync(CancellationToken ct)
    {
        string snapshot;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try { snapshot = JsonSerializer.Serialize(_fingerprints, _json); }
        finally { _gate.Release(); }
        await File.WriteAllTextAsync(_filePath, snapshot, ct).ConfigureAwait(false);
    }
}
```

---

## 8. Embedding Pipeline Stages (SOLID-S — each stage has one job)

### `DeltaEmbedStage.cs`  *(SOLID-S — delegates hashing to FileFingerprintService; DRY)*

```csharp
using Microsoft.Extensions.Options;
using Polly;

namespace Ragnar.Pipeline.Stages;

/// <summary>
/// Incremental embed-and-upsert: skips files whose SHA-256 matches the last run.
/// </summary>
/// <example><![CDATA[runner.AddStage(new DeltaEmbedStage(log, store, writer, opts));]]></example>
public sealed class DeltaEmbedStage : IPipelineStage<EmbeddingContext>
{
    private readonly ILogger              _logger;
    private readonly IFileFingerprintStore _fingerprintStore;
    private readonly IVectorStoreWriter   _writer;
    private readonly IOptions<RagnarConfig> _options;

    public DeltaEmbedStage(
        ILogger logger,
        IFileFingerprintStore fingerprintStore,
        IVectorStoreWriter writer,
        IOptions<RagnarConfig> options)
    {
        _logger         = GuardHelpers.NotNull(logger);
        _fingerprintStore = GuardHelpers.NotNull(fingerprintStore);
        _writer         = GuardHelpers.NotNull(writer);
        _options        = GuardHelpers.NotNull(options);
    }

    public string Name => "Delta Embed";

    public AsyncRetryPolicy? RetryPolicy => Policy
        .Handle<HttpRequestException>().Or<TimeoutException>()
        .WaitAndRetryAsync(
            [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)],
            (attempt, delay, ex, _) => _logger.LogWarning(ex, "Delta attempt {A} failed; retry in {D}", attempt, delay));

    public bool ShouldRun(EmbeddingContext ctx)
        => ctx.Documents is { Count: > 0 };

    public async Task ExecuteAsync(EmbeddingContext ctx, CancellationToken ct)
    {
        var docs = GuardHelpers.NotNull(ctx.Documents);
        await _fingerprintStore.InitializeAsync(ct).ConfigureAwait(false);

        var eligible = new List<CodeDocument>();
        var skipped  = 0;

        foreach (var doc in docs)
        {
            ct.ThrowIfCancellationRequested();
            var hash = FileFingerprintService.Hash(doc.Code);          // [DRY]

            if (await _fingerprintStore.IsUnchangedAsync(doc.FilePath, hash, ct).ConfigureAwait(false))
            {
                skipped++;
                continue;
            }

            eligible.Add(doc);
            await _fingerprintStore.RecordAsync(doc.FilePath, hash, ct).ConfigureAwait(false);
        }

        _logger.LogInformation("Delta: {T} docs, {E} changed, {S} skipped", docs.Count, eligible.Count, skipped);

        if (eligible.Count > 0)
        {
            await _fingerprintStore.FlushAsync(ct).ConfigureAwait(false);
            var result = await _writer.UpsertBatchAsync(eligible, ct).ConfigureAwait(false);
            _logger.LogInformation("Upsert: {Status}, {N} vectors", result.Status, result.CalculateSize);
        }
    }
}
```

### `BrandingStage.cs`  *(SOLID-S — pure display; no context mutation)*

```csharp
namespace Ragnar.Pipeline.Stages;

/// <summary>Renders the Ragnar banner and version on startup.</summary>
/// <example><![CDATA[runner.AddStage(new BrandingStage(log, header));]]></example>
public sealed class BrandingStage : IPipelineStage<EmbeddingContext>
{
    private readonly ILogger           _logger;
    private readonly IApplicationHeader _header;

    /// <param name="logger">Diagnostic logger.</param>
    /// <param name="header">Banner renderer.</param>
    public BrandingStage(ILogger logger, IApplicationHeader header)
    {
        _logger = GuardHelpers.NotNull(logger);
        _header = GuardHelpers.NotNull(header);
    }

    public string             Name        => "Branding";
    public AsyncRetryPolicy?  RetryPolicy => null;   // display stage — no retry
    public bool               ShouldRun(EmbeddingContext _) => true;

    public Task ExecuteAsync(EmbeddingContext _, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _logger.LogDebug("Rendering branding.");
        _header.RenderBranding();
        _logger.LogDebug("Branding rendered.");
        return Task.CompletedTask;
    }
}
```

---

## 9. Ollama / Embedding Abstractions

### `IEmbeddingGenerator` *(interface alias — keeps existing name)*

```csharp
namespace Ragnar.Embedding;

/// <summary>
/// Converts text into a fixed-size float vector.
/// </summary>
public interface IEmbeddingGenerator
{
    Task<Embedding<float>> GenerateAsync(string text, CancellationToken ct);
}
```

### `OllamaEmbeddingGenerator.cs` *(SOLID-D — depends on IOllamaApiClient, not concrete client)*

```csharp
namespace Ragnar.Embedding;

/// <summary>Generates embeddings via the Ollama embedding API.</summary>
public sealed class OllamaEmbeddingGenerator : IEmbeddingService
{
    private readonly IOllamaApiClient _client;

    public OllamaEmbeddingGenerator(IOllamaApiClient client)
        => _client = GuardHelpers.NotNull(client);

    public Task<Embedding<float>> GenerateAsync(string text, CancellationToken ct)
        => _client.EmbedAsync(text, ct);
}
```

### `GeneratorExtensions.cs` *(DRY — single guard pattern)*

```csharp
namespace Ragnar.Embedding;

/// <summary>Converts an <see cref="IOllamaApiClient"/> into an <see cref="IEmbeddingGenerator"/>.</summary>
/// <example><![CDATA[var gen = api.AsEmbeddingGenerator();]]></example>
public static class GeneratorExtensions
{
    /// <exception cref="ArgumentNullException"><paramref name="api"/> is null.</exception>
    /// <exception cref="InvalidCastException">Client does not implement the target interface.</exception>
    public static IEmbeddingGenerator AsEmbeddingGenerator(this IOllamaApiClient api)
    {
        GuardHelpers.NotNull(api);
        return api is IEmbeddingGenerator gen
            ? gen
            : throw new InvalidCastException(
                $"{nameof(IOllamaApiClient)} impl ({api.GetType().Name}) does not implement {nameof(IEmbeddingGenerator)}.");
    }
}
```

### `IOllamaClientFactory.cs` *(unchanged — clean)*

```csharp
namespace Ragnar.Embedding;

/// <summary>Creates and caches Ollama API client instances.</summary>
/// <example><![CDATA[var c = factory.GetClient(OllamaServiceType.Ollama);]]></example>
public interface IOllamaClientFactory
{
    IOllamaApiClient GetClient(OllamaServiceType serviceType);
}
```

### `OllamaChatClientBuilder.cs` *(unchanged — clean builder)*

```csharp
namespace Ragnar.Embedding;

/// <summary>Builds configured Ollama chat-client options.</summary>
/// <example><![CDATA[var b = new OllamaChatClientBuilder().ForService(type);]]></example>
public sealed class OllamaChatClientBuilder : IOllamaChatClientBuilder
{
    public OllamaChatClientBuilderConfigured ForService(OllamaServiceType type)
        => new(new OllamaClientOptions { ServiceType = type });

    public OllamaChatClientBuilderConfigured WithOptions(OllamaClientOptions options)
        => new(GuardHelpers.NotNull(options));
}
```

---

## 10. Vector Store

### `CollectionInfo.cs` *(unchanged — clean record)*

```csharp
namespace Ragnar.VectorStore;

/// <summary>Immutable snapshot of a Qdrant collection's metadata.</summary>
/// <example><![CDATA[var i = new CollectionInfo { Name = "ragnar", Dimension = 768 };]]></example>
public sealed record CollectionInfo
{
    public required string Name        { get; init; }
    public required int    Dimension   { get; init; }
    public required int    VectorsCount { get; init; }
    public required string Status      { get; init; }
}
```

### `IVectorStoreWriter.cs` *(contract)*

```csharp
namespace Ragnar.VectorStore;

public interface IVectorStoreWriter
{
    Task<UpsertResult> UpsertBatchAsync(IReadOnlyList<CodeDocument> docs, CancellationToken ct);
}
```

---

## 11. Output / Paths (SOLID-S — split concerns)

### `IPromptFormatter.cs`  *(SOLID-S — formatting is its own concern)*

```csharp
namespace Ragnar.Output;

/// <summary>Formats prompt strings for display.</summary>
public interface IPromptFormatter
{
    string Wrap(string prompt);
}

/// <summary>Default markdown-fence formatter.</summary>
public sealed class MarkdownPromptFormatter : IPromptFormatter
{
    public string Wrap(string prompt)
        => $"\n\n{PromptFormatting.Fence}\n{PromptFormatting.OriginalPromptLabel}\n{prompt}\n{PromptFormatting.OriginalPromptLabelEnd}{PromptFormatting.Fence}";
}
```

### `PathBuilder.cs`  *(SOLID-S — pure path construction)*

```csharp
namespace Ragnar.Output;

/// <summary>Builds filesystem paths from ordered segments.</summary>
/// <example><![CDATA[string dir = PathBuilder.ResponseDirectory(["src", "Ragnar"], baseDir);]]></example>
public static class PathBuilder
{
    /// <summary>Joins folder segments and appends the conventional "Response" leaf.</summary>
    public static string ResponseDirectory(IEnumerable<string> folders, string baseDir = "")
    {
        GuardHelpers.NotNull(folders);
        var parts = folders as IReadOnlyCollection<string> ?? [.. folders];
        var segs  = new List<string>(parts.Count + 2);

        if (!string.IsNullOrWhiteSpace(baseDir))
            segs.Add(baseDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

        segs.AddRange(parts);
        segs.Add(DomainDefaults.ResponseDir);
        return Path.Combine([.. segs]);
    }
}
```

### `ResponseSummaryWriter.cs`  *(extracted from the anonymous snippet in the question)*

```csharp
using System.Text;

namespace Ragnar.Output;

/// <summary>Writes per-record summary markdown files under a "Response" directory.</summary>
/// <example><![CDATA[await writer.WriteSummaryAsync(record, ct);]]></example>
public sealed class ResponseSummaryWriter
{
    private static readonly string _template = """
        # Summary

        **Question:** {0}

        **Answer:**
        {1}

        **Generated:** {2}
        """;

    private string? _responseDir;

    /// <summary>Writes a summary file and returns its full path.</summary>
    public async Task<string> WriteSummaryAsync(object? record, string answer, CancellationToken ct)
    {
        var sourceDir = Path.GetDirectoryName(GetFilename(record)) ?? Directory.GetCurrentDirectory();
        _responseDir ??= Directory.CreateDirectory(Path.Join(sourceDir, DomainDefaults.ResponseDir)).FullName;

        var fileName    = $"{Path.GetFileNameWithoutExtension(GetFilename(record))}_summary.md";
        var summaryPath = Path.Join(_responseDir, fileName);
        var content     = string.Format(_template, answer, DateTime.UtcNow.ToString("O"));

        await File.WriteAllTextAsync(summaryPath, content, Encoding.UTF8, ct).ConfigureAwait(false);
        return summaryPath;
    }

    private static string GetFilename(object? record) =>
        record?.GetType().GetProperty("Filename")?.GetValue(record)?.ToString()
        ?? throw new ArgumentException("Record must expose a 'Filename' property.");
}
```

---

## 12. Question Domain

### `QuestionsExtensions.cs`  *(DRY — shared filter helper)*

```csharp
namespace Ragnar.Domain;

/// <summary>Extension methods for <see cref="Question"/> collections.</summary>
/// <example><![CDATA[questions.ActiveOnly;]]></example>
public static class QuestionsExtensions
{
    public static IReadOnlyList<Question> ActiveOnly(this IReadOnlyList<Question> qs)
        => [.. qs.Where(q => q.IsEnabled)];

    public static IReadOnlyList<Question> InactiveOnly(this IReadOnlyList<Question> qs)
        => [.. qs.Where(q => !q.IsEnabled)];

    /// <summary>Filters by category; <c>null</c> or empty set returns all.</summary>
    public static IReadOnlyList<Question> WithCategory(this IReadOnlyList<Question> qs, HashSet<QuestionCategory>? categories)
    {
        if (categories is null or { Count: 0 })
            return [.. qs];
        return [.. qs.Where(q => categories.Contains(q.Category))];
    }
}
```

### `EnumConverter.cs`  *(unchanged — clean)*

```csharp
using CsvHelper;

namespace Ragnar.Domain;

/// <summary>CSV ↔ QuestionCategory converter.</summary>
/// <example><![CDATA[var c = new EnumConverter();]]></example>
public sealed class EnumConverter : ICsvConverter<QuestionCategory>
{
    public QuestionCategory Read(CsvReader reader, int index)
    {
        var value = reader.GetString(index);
        return Enum.TryParse<QuestionCategory>(value, out var match) ? match : QuestionCategory.Uncategorized;
    }

    public void Write(CsvWriter writer, QuestionCategory value) => writer.WriteField(value);
}
```

---

## 13. Assembly / Misc

### `AssemblyExtensions.cs`  *(unchanged — clean)*

```csharp
namespace Ragnar.Infrastructure;

/// <summary>Convenience accessor for the executing assembly's informational version.</summary>
/// <example><![CDATA[string v = Assembly.GetExecutingAssembly().InformationalVersion;]]></example>
public static class AssemblyExtensions
{
    public static string InformationalVersion(this Assembly asm)
        => asm.GetName().Version?.ToString() ?? "0.0.0";
}
```

---

## 14. DI Registration (DRY — single source, no duplicate extension files)

### `ServiceCollectionExtensions.cs`  *(DRY — one file replaces the two duplicate EmbeddingSetupExtension files)*

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ragnar.DependencyInjection;

/// <summary>
/// Registers all Ragnar services in a single extension method chain.
/// </summary>
/// <example><![CDATA[builder.Services.AddRagnar();]]></example>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers file-parsing singletons and the parser factory.</summary>
    public static IServiceCollection AddCodeParser(this IServiceCollection services)
    {
        services.AddSingleton<IFileParser>(sp =>
        {
            var logger  = sp.GetRequiredService<ILogger>();
            var chunker = sp.GetRequiredService<ISyntaxTreeChunker>();
            return new ParseCSharpFile(logger, chunker);
        });

        services.AddSingleton<IFileParser>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger>();
            var opt    = sp.GetRequiredService<IOptions<RagnarConfig>>();
            return new MarkdownFileParser(opt, logger);
        });

        // [SOLID-D] Fallback parser is injected, not created inline.
        services.AddSingleton<IFileParser>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger>();
            var opt    = sp.GetRequiredService<IOptions<RagnarConfig>>();
            return new MarkdownFileParser(opt, logger);   // default fallback
        });

        services.AddSingleton<IFileParseFactory, CodeParserFactory>();
        services.AddSingleton<FileEligibilityEvaluator>(sp =>
            new FileEligibilityEvaluator(sp.GetRequiredService<IOptions<RagnarConfig>>().Value.FileLoadOptions));
        services.AddSingleton<IFileDiscoveryService, FileDiscoveryService>();
        return services;
    }

    /// <summary>Registers the full embedding pipeline (generator, filter, writer, vector setup).</summary>
    public static IServiceCollection AddEmbeddingPipeline(this IServiceCollection services)
    {
        services.AddSingleton<IEmbeddingService, OllamaEmbeddingGenerator>();
        services.AddSingleton<QuestionFilterSelector>();
        services.AddSingleton<IQdrantPointFactory, PointStructFactory>();
        services.AddSingleton<IVectorSetup, VectorSetup>();
        services.AddSingleton<IVectorStoreWriter, VectorStoreWriter>();
        return services;
    }

    /// <summary>Registers fingerprinting infrastructure.</summary>
    public static IServiceCollection AddFingerprinting(this IServiceCollection services)
    {
        services.AddSingleton<IFingerprintReader, JsonFileFingerprintStore>();
        services.AddSingleton<IFingerprintWriter, JsonFileFingerprintStore>();
        services.AddSingleton<IFileFingerprintStore, JsonFileFingerprintStore>();
        return services;
    }

    /// <summary>Registers output / formatting services.</summary>
    public static IServiceCollection AddOutput(this IServiceCollection services)
    {
        services.AddSingleton<IPromptFormatter, MarkdownPromptFormatter>();
        services.AddSingleton<ResponseSummaryWriter>();
        return services;
    }

    /// <summary>One-shot convenience: registers everything.</summary>
    public static IServiceCollection AddRagnar(this IServiceCollection services)
        => services
            .AddCodeParser()
            .AddEmbeddingPipeline()
            .AddFingerprinting()
            .AddOutput();
}
```

---

## 15. `launchSettings.json` *(unchanged)*

```json
{
  "profiles": {
    "Ragnar": {
      "commandName": "Project"
    },
    "Container (Dockerfile)": {
      "commandName": "Docker"
    }
  }
}
```

---

## Summary of SOLID / DRY Changes

| Principle | What changed |
|---|---|
| **S** – Single Responsibility | `FileLoadOptions` → data only; eligibility moved to `FileEligibilityEvaluator`. `OutputPathHelper` → `PathBuilder` + `IPromptFormatter`. `GenerationOptions` → `LlmGenerationOptions` + `ConcurrencyOptions`. `DeltaEmbedStage` delegates hashing to `FileFingerprintService`. Both middlewares now inherit `StageMiddlewareBase`. |
| **O** – Open/Closed | `IFilterStrategy` + `QuestionFilterSelector` lets you add new categories without touching the selector. `IFileParser` + `CodeParserFactory` lets you add new language parsers via DI. `IPipelineStage<T>` lets new stages be added without modifying the runner. |
| **L** – Liskov Substitution | Every `IFileParser` implementation is substitutable; `IPipelineStage<T>` contract guarantees uniform `ShouldRun` / `ExecuteAsync` / `RetryPolicy` shape. |
| **I** – Interface Segregation | `IFileParser` split from `IFileReader`. `IFingerprintReader` / `IFingerprintWriter` split from `IFileFingerprintStore`. `IStageMetricWriter` isolated. |
| **D** – Dependency Inversion | `CodeParserFactory` no longer `new`s a parser inline. `DeltaEmbedStage` depends on `IFileFingerprintStore` (abstraction). Middlewares depend on `ILogger` / `IOutputWriter` (abstractions). `ServiceCollectionExtensions` is the single composition root. |
| **DRY** | Two duplicate `EmbeddingSetupExtension` files → one `ServiceCollectionExtensions`. `StageTimingMiddleware` + `ProgressMiddleware` share `StageMiddlewareBase`. `QdrantFilterBuilder` range logic extracted to `BuildRangeCondition`. SHA-256 computed once in `FileFingerprintService.Hash`. `GuardHelpers` replaces repeated `Guard.Against` calls. |
| **Bug fix** | `StageTimingMiddleware` previously started a `Stopwatch` but never recorded metrics on the *success* path. The new `StageMiddlewareBase.Invoke` sets `ctx.Metric` in **both** success and failure paths. |
| **Bug fix** | `CodeParserFactory` previously used `parsers.ToDictionary(p => p.SupportedExtensions[0])`, breaking when a parser lists multiple extensions. Now iterates all extensions. |
| **Bug fix** | `JsonFileFingerprintStore` used `lock` around `async` code (deadlock risk). Replaced with `SemaphoreSlim`. |
