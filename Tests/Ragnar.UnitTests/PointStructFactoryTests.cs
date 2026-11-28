// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================

namespace Ragnar.Tests;

/// <summary>Tests for building Qdrant PointStructs from CodeDocuments.</summary>
public sealed class PointStructFactoryTests
{
    private readonly PointStructFactory _factory = new();

    [Fact]
    public void BuildPointStructsValidInputReturnsSinglePointWithCorrectPayload()
    {
        // Arrange
        var pointId = new PointId(Guid.NewGuid());
        var embedding = new float[] { 0.1f, 0.2f, 0.3f };
        var doc = new CodeDocument
        {
            FileName = "Program.cs",
            FilePath = "/app/Program.cs",
            ElementType = "Class",
            ElementName = "Program",
            Code = "public class Program {}",
            Comment = "",
            CommentLength = 0,
            Category = "Refactor",
            ContentHash = "abc123"
        };

        // Act
        var points = _factory.BuildPointStructs(pointId, embedding, doc);

        // Assert
        var item = Assert.Single(points);
        Assert.Equal(pointId, item.Id);
        Assert.Equal(1, points.Count);
        Assert.Equal("Program.cs", item.Payload["FileName"].StringValue);
        Assert.Equal("abc123", item.Payload["ContentHash"].StringValue);
        Assert.Equal("Refactor", item.Payload["Category"].StringValue);
        Assert.Equal("public class Program {}", item.Payload["Code"].StringValue);
    }

    [Fact]
    public async Task BuildPointStructsEmbeddingNullThrowsArgumentNullException()
    {
        var doc = new CodeDocument()
        {
            Code = "",
            Comment = "",
            CommentLength = 0,
            ElementName = "",
            ElementType = "",
            FileName = "",
            FilePath = ""
        };

        Assert.Throws<ArgumentNullException>(() => _factory.BuildPointStructs(new PointId(Guid.Empty), null, doc));
    }
}
