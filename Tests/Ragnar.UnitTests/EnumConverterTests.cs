namespace Ragnar.Tests;

using CsvHelper;

using Xunit;

public sealed class EnumConverterTests
{
    private readonly EnumConverter _converter = new();

    [Fact]
    public void ReadShouldParseValidCategory()
    {
        using var textReader = new StringReader("Refactor");
        using var reader = CsvReader.Create(textReader, CsvReaderOptions.Default with { HasHeader = false }, leaveOpen: true);
        Assert.True(reader.Read());

        var result = _converter.Read(reader, 0);

        Assert.Equal(QuestionCategory.Refactor, result);
    }

    [Fact]
    public void ReadShouldReturnUncategorizedOnInvalidInput()
    {
        using var textReader = new StringReader("INVALID_ENUM");
        using var reader = CsvReader.Create(textReader, CsvReaderOptions.Default with { HasHeader = false }, leaveOpen: true);
        Assert.True(reader.Read());

        var result = _converter.Read(reader, 0);

        Assert.Equal(QuestionCategory.Uncategorized, result);
    }

    [Fact]
    public void WriteShouldFormatEnumToString()
    {
        using var textWriter = new StringWriter();
        using (var writer = CsvWriter.Create(textWriter))
        {
            _converter.Write(writer, QuestionCategory.Testing);
        }

        Assert.Equal("Testing", textWriter.ToString().Trim());
    }
}
