namespace Ragnar.IntegrationTests;

/// <summary> Validates the C# 14 extension members and lambda modifiers work correctly in assertions. </summary>
public sealed class CSharp14FeatureTests
{
    [Fact]
    public void ExtensionPropertiesShouldComputeCorrectlyOnDocumentLists()
    {
        // Arrange
        var docs = new List<CodeDocument>
        {
            new() { Code = "public class Foo {}", ElementName = "Foo", FilePath = "/a.cs", FileName="a.cs", Comment="", CommentLength=0, ElementType="" }
        };

        // Act & Assert via C# 14 Extension Property
        Assert.True(docs.HasNonEmptyPayload);

        // Act & Assert via 'in' lambda modifier extension method
        Assert.Equal(1, docs.CountByKeyword("Foo"));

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
        var ctx = new StageExecutionContext<object>(stageMock.Object, new object(), 0, 1)
        {
            Metric = new StageMetric { StageName = "Test", Success = true }
        };

        // Act & Assert via C# 14 Extension Property
        Assert.Equal("Name=Test, Success=True", ctx.MetricSummary);
    }

    [Fact]
    public void StringExtensionIgnoreCaseShouldWork()
    {
        Assert.True("Hello World".ContainsIgnoreCase("world"));
        Assert.False("Hello World".ContainsIgnoreCase("xyz"));
    }
}
