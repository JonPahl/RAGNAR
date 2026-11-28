namespace Ragnar.Tests;

public class VectorStoreBuilderTests
{
    private readonly Mock<ILogger> _loggerMock = new();
    private readonly Mock<IQdrantClient> _qdrantClientMock = new();
    private readonly string _vectorStoreName = "TestCollection";
    private readonly ulong _dimentions = 128;

    private readonly VectorStoreBuilder builder;

    private readonly RagnarConfig options;

    public VectorStoreBuilderTests()
    {
        options = new RagnarConfig
        {
            ApplicationOptions = new ApplicationOptions { VectorStoreName = _vectorStoreName, SourceDirectory = "" },
            EmbeddingOptions = new() { BatchSize = 0, Dimension = _dimentions, EmbeddingModel = "", Host = new Uri("http://localhost"), Timeout = TimeSpan.FromSeconds(5) },
            FileLoadOptions = new() { },
            GenerationOptions = new() { },
            OllamaOptions = new() { Host = new Uri("http://localhost"), LlmModel = "", Timeout = TimeSpan.FromSeconds(5) }
        };

        builder = new VectorStoreBuilder(_loggerMock.Object, Microsoft.Extensions.Options.Options.Create(options), _qdrantClientMock.Object);
    }

    [Fact]
    public async Task EnsureExistsAsyncPositivePath()
    {
        // Act
        await builder.EnsureExistsAsync(CancellationToken.None).ConfigureAwait(false);

        // Assert
        _qdrantClientMock.Verify(c => c.CollectionExistsAsync(_vectorStoreName, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnsureExistsAsyncNegativePath()
    {
        // Arrange
        _qdrantClientMock
            .Setup(c => c.CollectionExistsAsync(_vectorStoreName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await builder.EnsureExistsAsync(CancellationToken.None);

        // Assert
        _qdrantClientMock.Verify(c => c.CreateCollectionAsync(_vectorStoreName, It.IsAny<VectorParams>()), Times.Once);
    }


    [Fact]
    public async Task MakeIndexAsync_PositivePath()
    {
        // Arrange
        const string indexName = "TestIndex";

        // Act
        await builder.MakeIndexAsync(indexName, PayloadSchemaType.Keyword, CancellationToken.None);

        // Assert
        _qdrantClientMock.Verify(c => c.GetCollectionInfoAsync(_vectorStoreName, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MakeIndexesAsync_PositivePath()
    {
        // Arrange        
        //    //var vectorStoreName = "TestCollection";
        var indexes = new[] { ("Field1", PayloadSchemaType.Keyword), ("Field2", PayloadSchemaType.Integer) };


        // Act
        await builder.MakeIndexesAsync(indexes, CancellationToken.None);

        // Assert
        foreach (var index in indexes)
        {
            _qdrantClientMock.Verify(c => c.CreatePayloadIndexAsync(_vectorStoreName, index.Item1, index.Item2), Times.Once);
        }
        //        qdrantClientMock.Verify(c => c.CreatePayloadIndexAsync(vectorStoreName, index.Item1, index.Item2, cancellationToken: It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BuildAsync_PositivePath()
    {
        // Arrange
        //var loggerMock = new Mock<ILogger>();
        //var qdrantClientMock = new Mock<IQdrantClient>();

        //var vectorStoreName = "TestCollection";

        var indexes = new[] { ("Field1", PayloadSchemaType.Keyword), ("Field2", PayloadSchemaType.Integer) };

        //var options = new RagnarConfig { ApplicationOptions = new VectorStoreOptions { VectorStoreName = vectorStoreName } };
        //var builder = new VectorStoreBuilder(loggerMock.Object, options, qdrantClientMock.Object);

        //// Act
        //await builder.BuildAsync(indexes, CancellationToken.None).ConfigureAwait(false);

        // Assert
        _qdrantClientMock.Verify(c => c.CollectionExistsAsync(_vectorStoreName, It.IsAny<CancellationToken>()), Times.Once);
    }
}

