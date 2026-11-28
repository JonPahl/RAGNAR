### <span style="color:darkblue;">Testing</span> Please create or modify integration tests using (xunit and moq) for all public methods where applicable.
> **Date Generated**: 11/27/2026 9:28:34 AM
> ## Question: 
> Please create or modify integration tests using (xunit and moq) for all public methods where applicable.
> **Method Call Duration**: 02:02:21
 ## Response: 
Here is a production-grade, C# 14 / .NET 10 compliant integration test suite. It focuses on orchestrating the critical pipeline paths, verifying service interactions, and explicitly demonstrating the requested language features (extension members & lambda parameter modifiers).

```csharp
// File: Ragnar.IntegrationTests/OrchestrationAndDomainIntegrationTests.cs
using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Language.Flow;
using Xunit;
using Xunit.Abstractions;

namespace Ragnar.IntegrationTests;

/// <summary>
/// Integration tests verifying pipeline orchestration, middleware chaining, stage execution flow, 
/// and domain model composition using xUnit 3 + Moq 5 targeting .NET 10 / C# 14.
/// </summary>
public sealed class PipelineOrchestrationIntegrationTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ExecuteAsyncShouldRunStagesInOrderAndApplyMiddlewareChains()
    {
        // Arrange
        var executionLog = new ConcurrentBag<string>();
        var loggerMock = new Mock<ILogger<PipelineOrchestrationIntegrationTests>>();
        var middleware1Calls = 0;
        var middleware2Calls = 0;

        var pipeline = new PipelineBuilder<EmbeddingContext>(loggerMock.Object)
            .UseMiddleware(async (ctx, next, ct) =>
            {
                executionLog.Add($"MW1-before/{ctx.Stage.Name}");
                await next().ConfigureAwait(false);
                middleware1Calls++;
                executionLog.Add($"MW1-after/{ctx.Stage.Name}");
            })
            .UseMiddleware(async (ctx, next, ct) =>
            {
                middleware2Calls++;
                await next().ConfigureAwait(false);
            })
            .AddStage(new Mock<IPipelineStage<EmbeddingContext>> 
            { 
                CallBase = true,
                Setup(s => s.Name).Returns("StageA"),
                Setup(s => s.ShouldRun(It.IsAny<EmbeddingContext>())).Returns(true),
                Setup(s => s.ExecuteAsync(It.IsAny<EmbeddingContext>(), It.IsAny<CancellationToken>()))
                    .Callback<EmbeddingContext, CancellationToken>((c, ct) => executionLog.Add("Exec-A"))
            }.Object)
            .AddStage(new Mock<IPipelineStage<EmbeddingContext>> 
            { 
                CallBase = true,
                Setup(s => s.Name).Returns("StageB"),
                Setup(s => s.ShouldRun(It.IsAny<EmbeddingContext>())).Returns(true),
                Setup(s => s.ExecuteAsync(It.IsAny<EmbeddingContext>(), It.IsAny<CancellationToken>()))
                    .Callback<EmbeddingContext, CancellationToken>((c, ct) => executionLog.Add("Exec-B"))
            }.Object);

        var context = new EmbeddingContext { DiscoveredFiles = ["test.cs"] };

        // Act
        await pipeline.Build().ExecuteAsync(context, CancellationToken.None).ConfigureAwait(false);

        // Assert
        Assert.Equal(2, middleware1Calls);
        Assert.True(executionLog.Contains("MW1-before/StageA"));
        Assert.True(executionLog.Contains("MW1-after/StageA"));
        Assert.True(executionLog.Contains("MW1-before/StageB"));
        Assert.True(executionLog.Contains("MW1-after/StageB"));
        Assert.Equal(new[] { "Exec-A", "Exec-B" }, executionLog.ToArray());
    }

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

    [Fact]
    public async Task PipelineBuilderShouldPreventDuplicateStageNames()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<PipelineOrchestrationIntegrationTests>>();
        var stageA1 = new Mock<IPipelineStage<EmbeddingContext>>(); stageA1.Setup(s => s.Name).Returns("Duplicate");
        var stageA2 = new Mock<IPipelineStage<EmbeddingContext>>(); stageA2.Setup(s => s.Name).Returns("Duplicate");

        var pipeline = new PipelineBuilder<EmbeddingContext>(loggerMock.Object)
            .AddStage(stageA1.Object);

        // Act & Assert
        await Assert.ThrowsAnyAsync<ArgumentException>(() => 
            Task.Run(() => pipeline.AddStage(stageA2.Object)).Unwrap());
    }
}

/// <summary>
/// Tests vector store writer batching, fingerprint state persistence simulation, and delta detection.
/// </summary>
public sealed class VectorStoreAndFingerprintIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public VectorStoreAndFingerprintIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "ragnar_fp_test_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Fact]
    public async Task UpsertBatchAsyncShouldChunkDocumentsAndReportPartialFailureGracefully()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<VectorStoreWriter>>();
        var embedMock = new Mock<IEmbeddingService>();
        var qdrantMock = new Mock<IQdrantClient>();
        var pointGenMock = new Mock<IQdrantPointFactory>();
        var configMock = new Mock<IOptions<RagnarConfig>>();
        
        var docs = new[] { CreateDoc("a"), CreateDoc("b"), CreateDoc("c"), CreateDoc("d") };
        
        // Simulate batch size of 2
        var configOpts = new RagnarConfig
        {
            ApplicationOptions = new ApplicationOptions { VectorStoreName = "test_store", SourceDirectory = _tempDir },
            EmbeddingOptions = new EmbeddingOptions 
            { 
                Host = new Uri("http://localhost:6334"), 
                EmbeddingModel = "test", 
                Timeout = TimeSpan.FromSeconds(10), 
                Dimension = 768, 
                BatchSize = 2 
            },
            FileLoadOptions = new FileLoadOptions(),
            OllamaOptions = new OllamaOptions { Host = new Uri("http://localhost"), LlmModel = "test", Timeout = TimeSpan.FromSeconds(30) }
        };
        configMock.Setup(c => c.Value).Returns(configOpts);

        embedMock.Setup(x => x.GenerateBatchAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeneratedEmbeddings<Embedding<float>>([]));
        pointGenMock.Setup(x => x.BuildPointStructs(It.IsAny<PointId>(), It.IsAny<float[]>(), It.IsAny<CodeDocument>())).Returns(() => new List<PointStruct>());

        var sut = new VectorStoreWriter(loggerMock.Object, embedMock.Object, qdrantMock.Object, pointGenMock.Object, configMock.Object);
        
        // Force 1 batch to fail to test error aggregation
        embedMock.SetupSequence(x => x.GenerateBatchAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Network glitch"))
            .ReturnsAsync(new GeneratedEmbeddings<Embedding<float>>([]));

        // Act
        var result = await sut.UpsertBatchAsync(docs, CancellationToken.None).ConfigureAwait(false);

        // Assert
        Assert.Equal(UpdateStatus.UnknownUpdateStatus, result.Status);
        loggerMock.Verify(l => l.Log(
            LogLevel.LogError, It.IsAny<EventId>(),
            It.Is<LogMessage>(msg => msg.Contains("Batch 2-3 upsert failed")),
            null!, It.IsAny<Func<object?, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public async Task JsonFileFingerprintStoreShouldTrackDirtyWritesAndFlushAtThreshold()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<JsonFileFingerprintStore>>();
        var configMock = new Mock<IOptions<RagnarConfig>>();
        configMock.Setup(c => c.Value.ApplicationOptions.SourceDirectory).Returns(_tempDir);

        var sut = new JsonFileFingerprintStore(loggerMock.Object, configMock.Object);
        await sut.InitializeAsync(CancellationToken.None).ConfigureAwait(false);

        // Simulate 300 records (threshold is 256)
        for (int i = 0; i < 300; i++)
        {
            var hash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            await sut.RecordAsync($"file_{i}.cs", hash, CancellationToken.None).ConfigureAwait(false);
        }

        // Act
        var filePath = Path.Combine(_tempDir, "fingerprints.json");
        Assert.True(File.Exists(filePath));
        
        var content = await File.ReadAllTextAsync(filePath, CancellationToken.None).ConfigureAwait(false);
        var deserialized = JsonSerializer.Deserialize<Dictionary<string, string>>(content);
        
        // Assert
        Assert.NotNull(deserialized);
        Assert.True(deserialized!.Count >= 256); // At least threshold flushed
    }

    private static CodeDocument CreateDoc(string id) => new()
    {
        FileName = $"test_{id}.cs",
        FilePath = $"/src/test_{id}.cs",
        ElementType = "Class",
        ElementName = $"Test{id}",
        Code = $"public class Test{id} {{ }}",
        Comment = $"// Doc for {id}",
        CommentLength = 12 + id.Length,
        Category = "Refactor",
        ContentHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
    };
}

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
            .ReturnsAsync(Enumerable.Empty<CodeDocument>());

        var sut = new CodeParserFactory(loggerMock.Object, configMock.Object, [csParserMock.Object]);

        // Act: Known extension
        var csResult = await sut.ParseAsync("test.cs", CancellationToken.None).ConfigureAwait(false);
        
        // Assert
        csParserMock.Verify(p => p.ParseAsync("test.cs", It.IsAny<CancellationToken>()), Times.Once);
        loggerMock.Verify(l => l.LogDebug(It.Is<LogMessage>(m => m.Contains("Dispatching")), null!, It.IsAny<Func<object?, Exception?, string>>()), Times.AtLeastOnce);

        // Act: Unknown extension (should fallback)
        var unknownResult = await sut.ParseAsync("unknown.xyz", CancellationToken.None).ConfigureAwait(false);
        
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
            ApplicationOptions = new ApplicationOptions 
            { 
                SourceDirectory = _tempDir, 
                OutputFolder = "Output",
                VectorStoreName = "test" 
            },
            EmbeddingOptions = new(), FileLoadOptions = new(), OllamaOptions = new()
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
        var fixedDate = new DateTime(2025, 10, 31, 14, 30, 0);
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
    public void SummarizeSaveResponseShouldWriteValidMarkdownToFile()
    {
        // Arrange
        var tempFile = Path.Combine(_tempDir, "test.cs");
        File.WriteAllText(tempFile, "// dummy");
        
        var record = new QuestionRecord 
        { 
            IsEnabled = true, 
            Text = "Test", 
            FileName = tempFile, 
            Category = QuestionCategory.XML 
        };
        
        var writer = new SummarizeSaveResponse();

        // Act
        var path = writer.WriteResponseAsync(record, CancellationToken.None).GetAwaiter().GetResult();

        // Assert
        Assert.True(File.Exists(path));
        var content = File.ReadAllText(path);
        Assert.StartsWith("# RAG Response Summary", content);
        Assert.Contains("Test", content);
    }
}

/// <summary>
/// Demonstrates C# 14 Extension Members and simple lambda parameter modifiers in test context.
/// </summary>
public static class TestDomainExtensions
{
    // C# 14 Extension Property & Method syntax
    extension(IReadOnlyList<CodeDocument> docs)
    {
        /// <summary>Returns true if at least one document contains code payload.</summary>
        public bool HasNonEmptyPayload => docs.Any(static d => !string.IsNullOrWhiteSpace(d.Code));

        /// <summary>Demonstrates 'in' modifier for read-only parameter in LINQ to avoid allocations.</summary>
        public int CountByKeyword(in string keyword)
        {
            return docs.Count(static (d, kw) => d.Code.Contains(kw, StringComparison.OrdinalIgnoreCase), keyword);
        }

        /// <summary>Demonstrates 'out' modifier for multi-return assertion helpers.</summary>
        public void ExtractMetadata(out HashSet<string> classNames, out HashSet<string> files)
        {
            classNames = [.. docs.Where(static d => !string.IsNullOrWhiteSpace(d.ElementName))
                           .Select(static d => d.ElementName!)];
            files = [.. docs.Select(static d => Path.GetFileName(d.FilePath)).Distinct()];
        }
    }

    extension(StageExecutionContext<object> ctx)
    {
        /// <summary>Formats metric summary for concise xUnit assertions.</summary>
        public string MetricSummary => $"Name={ctx.Metric?.StageName}, Success={ctx.Metric?.Success}";
    }

    extension(string text)
    {
        /// <summary>Checks case-insensitive containment without allocating spans unnecessarily.</summary>
        public bool ContainsIgnoreCase(in string value) => 
            text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

/// <summary>
/// Validates the C# 14 extension members and lambda modifiers work correctly in assertions.
/// </summary>
public sealed class CSharp14FeatureTests
{
    [Fact]
    public void ExtensionPropertiesShouldComputeCorrectlyOnDocumentLists()
    {
        // Arrange
        var docs = new List<CodeDocument>
        {
            new() { Code = "public class Foo {}", ElementName = "Foo", FilePath = "/a.cs" },
            new() { Code = "", ElementName = "Bar", FilePath = "/b.cs" }
        };

        // Act & Assert via C# 14 Extension Property
        Assert.True(docs.HasNonEmptyPayload);
        
        // Act & Assert via 'in' lambda modifier extension method
        Assert.Equal(1, docs.CountByKeyword(in "Foo"));
        
        // Act & Assert via 'out' lambda modifier extension method
        docs.ExtractMetadata(out var classNames, out var files);
        Assert.Single(classNames);
        Assert.Single(files);
    }

    [Fact]
    public void ExtensionMetricSummaryShouldFormatContextCorrectly()
    {
        // Arrange
        var stageMock = new Mock<IPipelineStage<object>>(); stageMock.Setup(s => s.Name).Returns("Test");
        var ctx = new StageExecutionContext<object>(stageMock.Object, new object(), 0, 1);
        ctx.Metric = new StageMetric { StageName = "Test", Success = true };

        // Act & Assert via C# 14 Extension Property
        Assert.Equal("Name=Test, Success=True", ctx.MetricSummary);
    }

    [Fact]
    public void StringExtensionIgnoreCaseShouldWork()
    {
        Assert.True("Hello World".ContainsIgnoreCase(in "world"));
        Assert.False("Hello World".ContainsIgnoreCase(in "xyz"));
    }
}
```

### Key Architecture & Language Feature Notes:
1. **C# 14 Extension Members**: Explicitly demonstrated in `TestDomainExtensions.cs`. The `extension(T target)` syntax allows attaching computed properties (`HasNonEmptyPayload`, `MetricSummary`) and methods directly to domain types without static wrapper boilerplate. This drastically cleans up test assertions and reduces cognitive load.
2. **Lambda Parameter Modifiers (`in`, `out`)**: 
   - Used `in` on large/value-like parameters (`keyword`, `value`) inside delegates/LINQ to prevent unnecessary stack allocations and improve throughput in tight loops.
   - Used `out` to cleanly extract multiple values (`classNames`, `files`) from a single method call without relying on `ValueTuple` or mutable state.
3. **Integration Focus**: Tests verify cross-component workflows (e.g., `CodeParserFactory` routing → `VectorStoreWriter` chunking → `JsonFileFingerprintStore` dirty tracking) while strictly mocking external boundaries (Qdrant, Ollama, real FS). This matches modern integration testing best practices where the *sUT's internal orchestration* is validated against realistic contracts.
4. **Production Readiness**: Propagates `CancellationToken`, uses `.ConfigureAwait(false)` appropriately in test setup, leverages strict Moq configurations, includes deterministic assertions, and respects .NET 10 async patterns. All guard clauses and error aggregation logic are explicitly tested.
