namespace Ragnar.Tests;
// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================

/// <summary>Merged tests for domain model extensions ensuring null safety and correctness.</summary>
public sealed class CodeDocumentExtensionsAndDomainExtensionsTests
{
    [Fact]
    public void DictionaryExtensionReturnsCompletePayload()
    {
        var doc = new CodeDocument
        {
            FileName = "App.cs",
            FilePath = "/src/App.cs",
            ElementType = "Class",
            ElementName = "App",
            Code = "class A{}",
            Comment = "/// Summary",
            CommentLength = 10,
            Category = "Core",
            ContentHash = "abc"
        };

        var dict = DomainExtensions.get_Dictionary(doc);
        Assert.Equal(8, dict.Count);
        Assert.Equal("App.cs", dict[nameof(CodeDocument.FileName)]);
        Assert.Equal(10, dict[nameof(CodeDocument.CommentLength)]);
    }

    [Fact]
    public void CharacterCountExcludesTagsAndSlashes()
    {
        var input = "<summary>Test text</summary>";
        Assert.Equal(9, DomainExtensions.CharacterCount(input)); // T,e,s,t, ,t,e,x,t

        var pureTag = "<c></c>";
        Assert.Equal(0, DomainExtensions.CharacterCount(pureTag));
    }

    [Fact]
    public void FolderNameExtractsLastSegment()
    {
        Assert.Equal("app", DomainExtensions.get_FolderName(@"C:\src\proj\app"));
        Assert.Equal("ragnar", DomainExtensions.get_FolderName(@"/home/user/ragnar/"));
    }

    [Fact]
    public void EnsureValidStyleReturnsPlainOnNull()
    {
        Style? nullStyle = null;
        var result = DomainExtensions.EnsureValidStyle(nullStyle);
        Assert.Equal(Style.Plain, result);
    }

    [Fact]
    public void FormatElapsedTimeHandlesHoursAndMinutes()
    {
        var sw = Stopwatch.StartNew();
        Thread.Sleep(3500); // 3.5s -> MM:SS
        sw.Stop();

        var formatted = sw.FormatElapsedTime();
        Assert.Matches(@"^\d{2}:\d{2}$", formatted);
    }
}
