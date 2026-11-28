namespace Ragnar.Tests.Services;

/// <summary>
/// Tests for <see cref="CodeDocumentBuilder"/> leveraging fluent chaining validation.
/// </summary>
public sealed class CodeDocumentBuilderTests
{
    [Fact]
    public void WithTextReturnsBuilderForChaining()
    {
        var builder = new CodeDocumentBuilder();
        var result = builder.Code("public class Foo {}");

        Assert.Same(builder, result);
    }

    [Fact]
    public void BuildVerifiesAllRequiredFieldsAreAssigned()
    {
        var doc = new CodeDocumentBuilder()
            .FileName("app.cs")
            .FilePath("/src/app.cs")
            .Element("Class", "Foo")
            .Code("public class Foo {}")
            .Comment("/// Summary")
            .Build();

        Assert.Equal("app.cs", doc.FileName);
        Assert.Equal("/src/app.cs", doc.FilePath);
        Assert.Equal("Class", doc.ElementType);
        Assert.Equal("Foo", doc.ElementName);
        Assert.Equal("public class Foo {}", doc.Code);
        Assert.Equal("/// Summary", doc.Comment);
        Assert.Equal(11, doc.CommentLength);
    }

    [Fact]
    public void BuildWithEmptyTextOrKeyThrowsArgumentException()
    {
        var builder = new CodeDocumentBuilder().FileName("x.cs");

        Assert.Throws<ArgumentException>(() => builder.Build());
    }
}
