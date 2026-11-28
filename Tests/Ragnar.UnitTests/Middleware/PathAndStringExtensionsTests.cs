namespace Ragnar.Tests.Middleware;

/// <summary>
/// Tests for <see cref="PathExtensions"/> and <see cref="CountExtensions"/> using C# 14 extension properties.
/// </summary>
public sealed class PathAndStringExtensionsTests
{
    [Fact]
    public void ExpandDirectoryExpandsEnvironmentVariablesAndValidatesExistence()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // Simulate environment variable expansion safely in test scope
            Environment.SetEnvironmentVariable("TEST_RAGNAR_DIR", tempDir);
            var result = $"%TEST_RAGNAR_DIR%".ExpandDirectory();

            Assert.Equal(Path.GetFullPath(tempDir), result);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEST_RAGNAR_DIR", null!);
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void ExpandDirectoryThrowsOnMissingDirectory()
    {
        var nonExistent = @"C:\nonexistent_folder_xyz";

        Assert.Throws<DirectoryNotFoundException>(() => nonExistent.ExpandDirectory());
    }

    [Fact]
    public void StringExtensionsCharacterCountExcludesTags()
    {
        var xml = "<summary>Test text</summary>";
        var count = xml.CharacterCount(); // C# 14 Extension Property

        Assert.Equal(9, count); // T,e,s,t,t,e,x,t
    }

    [Fact]
    public void StringExtensionsFolderNameExtractsLastSegment()
    {
        var path = @"/home/user/projects/ragnar/";
        var name = path.FolderName; // C# 14 Extension Property

        Assert.Equal("ragnar", name);
    }

    [Fact]
    public void CodeDocumentExtensionsCountContainingWithLambdaModifier()
    {
        var docs = new List<CodeDocument>
        {
            new() { Code = "public class A {}", FilePath = "A.cs", Comment="", CommentLength=0, ElementName="", ElementType="", FileName ="A.cs" },
            new() { Code = "interface IBar {}", FilePath = "B.cs", Comment="", CommentLength=0, ElementName="", ElementType="", FileName ="A.cs" },
            new() { Code = "public class A {}", FilePath = "C.cs", Comment="", CommentLength=0, ElementName="", ElementType="", FileName ="A.cs" }
        };

        var count = docs.CountContaining("A");

        Assert.Equal(3, count);
    }
}
