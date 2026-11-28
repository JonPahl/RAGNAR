namespace Ragnar.Tests.Middleware;

/// <summary>Tests for <see cref="GeneratorExtensions"/> and <see cref="FluentValidationExtensions"/>.</summary>
public sealed class GeneratorAndFluentValidationTests
{
    [Fact]
    public void AsEmbeddingGeneratorReturnsTypedGeneratorWhenImplemented()
    {
        var client = new Mock<IOllamaApiClient>();
        var embeddingClient = client.As<IEmbeddingGenerator<string, Embedding<float>>>();

        var result = client.Object.AsEmbeddingGenerator();

        Assert.Same(embeddingClient.Object, result);
        Assert.IsAssignableFrom<IEmbeddingGenerator<string, Embedding<float>>>(result);
    }

    [Fact]
    public void AsEmbeddingGeneratorThrowsOnMissingInterface()
    {
        var client = new Mock<IOllamaApiClient>().Object;

        Assert.Throws<InvalidCastException>(() => client.AsEmbeddingGenerator());
    }

    [Fact]
    public void IsValidUriAcceptsAbsoluteUrisAndRejectsRelativeValues()
    {
        var validator = new UriInputValidator();

        var valid = validator.Validate(new UriInput("https://example.com/resource"));
        var invalid = validator.Validate(new UriInput("relative/path"));

        Assert.True(valid.IsValid);
        Assert.False(invalid.IsValid);
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(UriInput.Value)
            && error.ErrorMessage == "'Value' must be a valid absolute URI.");
    }

    private sealed record UriInput(string Value);

    private sealed class UriInputValidator : AbstractValidator<UriInput>
    {
        public UriInputValidator() => RuleFor(input => input.Value).IsValidUri();
    }
}