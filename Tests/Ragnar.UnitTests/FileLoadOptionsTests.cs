namespace Ragnar.Tests;

public sealed class FileLoadOptionsTests
{
    [Fact]
    public void IsEligibleShouldAllowMatchingExtensions()
    {
        // Arrange
        var opts = new FileLoadOptions { AllowedExtensions = [".cs", ".md"] };
        using var stream = new MemoryStream();
        var fileInfo = new FileInfo("test.cs");

        // Act & Assert
        Assert.True(opts.IsEligible(fileInfo));
    }

    [Theory]
    [InlineData(".json")]
    [InlineData(".txt")]
    public void IsEligibleShouldRejectNonAllowedExtensions(string ext)
    {
        // Arrange
        var opts = new FileLoadOptions { AllowedExtensions = [".cs"] };
        using var stream = new MemoryStream();
        var fileInfo = new FileInfo($"test{ext}");

        // Act & Assert
        Assert.False(opts.IsEligible(fileInfo));
    }

    [Fact]
    public void IsEligibleShouldSkipExcludedDirectories()
    {
        // Arrange
        var opts = new FileLoadOptions { ExcludedDirectories = ["bin", "obj"] };
        var fileInfo = new FileInfo("src/obj/Test.cs");

        // Act & Assert
        Assert.False(opts.IsEligible(fileInfo));
    }

    [Fact]
    public void ValidateShouldReturnErrorsForEmptyExtensions()
    {
        // Arrange
        var opts = new FileLoadOptions { AllowedExtensions = [] };

        // Act
        var errors = opts.Validate();

        // Assert
        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("allowed extension"));
    }

    [Fact]
    public void ValidateShouldReturnErrorsForInvalidDirectoryNames()
    {
        // Arrange
        var opts = new FileLoadOptions
        {
            AllowedExtensions = [".cs"],
            ExcludedDirectories = ["valid", "has\\slash"]
        };

        // Act
        var errors = opts.Validate();

        // Assert
        Assert.Contains(errors, e => e.Contains("has\\slash"));
    }
}
