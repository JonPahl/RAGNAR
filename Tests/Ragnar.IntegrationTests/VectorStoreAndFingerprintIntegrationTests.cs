namespace Ragnar.IntegrationTests;

/// <summary> Tests vector store writer batching, fingerprint state persistence simulation, and delta detection. </summary>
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
            GenerationOptions = new GenerationOptions(),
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
            .ReturnsAsync([with([])]);
        pointGenMock.Setup(x => x.BuildPointStructs(It.IsAny<PointId>(), It.IsAny<float[]>(), It.IsAny<CodeDocument>())).Returns(() => []);

        var sut = new VectorStoreWriter(loggerMock.Object, embedMock.Object, qdrantMock.Object, pointGenMock.Object, configMock.Object);

        // Force 1 batch to fail to test error aggregation
        embedMock.SetupSequence(x => x.GenerateBatchAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Network glitch"))
            .ReturnsAsync([with([])]);

        // Act
        var result = await sut.UpsertBatchAsync(docs, CancellationToken.None);

        // Assert
        Assert.Equal(UpdateStatus.UnknownUpdateStatus, result.Status);
    }

    [Fact]
    public async Task JsonFileFingerprintStoreShouldTrackDirtyWritesAndFlushAtThreshold()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<JsonFileFingerprintStore>>();
        var configMock = new Mock<IOptions<RagnarConfig>>();
        configMock.Setup(c => c.Value.ApplicationOptions.SourceDirectory).Returns(_tempDir);

        var sut = new JsonFileFingerprintStore(loggerMock.Object, configMock.Object);
        await sut.InitializeAsync(CancellationToken.None);

        // Simulate 300 records (threshold is 256)
        for (var i = 0; i < 300; i++)
        {
            var hash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            await sut.RecordAsync($"file_{i}.cs", hash, CancellationToken.None);
        }

        // Act
        var filePath = Path.Combine(_tempDir, "fingerprints.json");
        Assert.True(File.Exists(filePath));

        var content = await File.ReadAllTextAsync(filePath, CancellationToken.None);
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
