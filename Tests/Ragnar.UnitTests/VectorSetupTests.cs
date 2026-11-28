// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================
namespace Ragnar.Tests;

public sealed class VectorSetupTests
{
    private readonly Mock<ILogger<VectorSetup>> _loggerMock = new();
    private readonly Mock<IVectorStoreBuilder> _builderMock = new();
    private readonly Mock<IOutputWriter> _writerMock = new();

    [Fact]
    public async Task EnsureCollectionExistsAsyncNotExistsCreatesAndLogs()
    {
        // Arrange
        _builderMock.Setup(b => b.BuildAsync(It.IsAny<IEnumerable<(string, PayloadSchemaType)>>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(false);
        _builderMock.Setup(b => b.CreateAsync(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(_builderMock.Object);

        var setup = new VectorSetup(_loggerMock.Object, _builderMock.Object, _writerMock.Object);

        // Act
        await setup.EnsureCollectionExistsAsync(CancellationToken.None);

        // Assert
        _builderMock.Verify(b => b.CreateAsync(It.IsAny<CancellationToken>()), Times.Once);
        _writerMock.Verify(w => w.MarkupLine(" ☑  Collection Exists", It.IsAny<Style>()), Times.Once);
    }

    [Fact]
    public async Task EnsureCollectionExistsAsyncAlreadyExistsSkipsCreation()
    {
        _builderMock.Setup(b => b.BuildAsync(It.IsAny<IEnumerable<(string, PayloadSchemaType)>>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(true);

        var setup = new VectorSetup(_loggerMock.Object, _builderMock.Object, _writerMock.Object);

        await setup.EnsureCollectionExistsAsync(CancellationToken.None);

        _builderMock.Verify(b => b.CreateAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
