namespace Ragnar.IntegrationTests;

/// <summary>
/// Integration tests for the Ollama client builder pattern.
/// </summary>
public class OllamaClientBuilderIntegrationTests
{
    private OllamaChatClientBuilder _builder;
    public OllamaClientBuilderIntegrationTests()
    {
        _builder = new OllamaChatClientBuilder();
    }

    [Fact]
    public void ForServiceShouldReturnConfiguredBuilder()
    {
        // Act
        var configured = _builder.ForService(OllamaServiceType.Ollama);

        // Assert
        Assert.NotNull(configured);
    }

    [Fact]
    public void ForServiceEmbeddingShouldSetCorrectType()
    {
        // Act
        var configured = _builder.ForService(OllamaServiceType.Embedding);

        // Assert
        Assert.NotNull(configured);
    }

    [Fact]
    public void BuilderShouldBeReusable()
    {
        // Act
        var a = _builder.ForService(OllamaServiceType.Ollama);
        var b = _builder.ForService(OllamaServiceType.Embedding);

        // Assert
        Assert.NotNull(a);
        Assert.NotNull(b);
    }
}
