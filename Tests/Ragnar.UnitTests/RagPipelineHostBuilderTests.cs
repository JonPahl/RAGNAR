using Ragnar.Ollama;

namespace Ragnar.Tests;

public sealed class RagPipelineHostBuilderTests
{
    [Fact]
    public void AddCoreServicesShouldRegisterKeyedSingletons()
    {
        var services = new ServiceCollection();
        services.AddCoreServices();
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetKeyedService<IChatPromptProvider>("Common"));
        Assert.NotNull(provider.GetKeyedService<IChatPromptProvider>("Summary"));
    }

    [Fact]
    public void AddInfrastructureShouldRegisterQdrantAndOllamaClients()
    {
        var services = CreateServicesWithOptionsAndLogging();
        services.AddInfrastructure();
        using var provider = services.BuildServiceProvider();

        Assert.IsType<QdrantClient>(provider.GetRequiredService<IQdrantClient>());
        Assert.IsType<OllamaChatService>(provider.GetRequiredService<IOllamaGenerationService>());
        Assert.IsType<OllamaClientFactory>(provider.GetRequiredService<IOllamaClientFactory>());
    }

    [Fact]
    public void AddQuestionPipelineShouldRegisterOrchestrators()
    {
        var services = CreateServicesWithOptionsAndLogging();
        services.AddCoreServices();
        services.AddInfrastructure();
        services.AddQuestionPipeline();
        using var provider = services.BuildServiceProvider();

        Assert.IsType<RagOrchestrator>(provider.GetRequiredService<IRagOrchestrator>());
        Assert.IsType<ContextRetriever>(provider.GetRequiredService<IContextRetriever>());
    }

    private static ServiceCollection CreateServicesWithOptionsAndLogging()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ILogger>(sp => sp.GetRequiredService<ILoggerFactory>().CreateLogger("Ragnar.Tests"));
        services.AddSingleton<IOptions<RagnarConfig>>(Microsoft.Extensions.Options.Options.Create(new RagnarConfig
        {
            ApplicationOptions = new() { SourceDirectory = Path.GetTempPath(), VectorStoreName = "TestStore" },
            GenerationOptions = new(),
            EmbeddingOptions = new()
            {
                Host = new Uri("http://localhost:6334"),
                EmbeddingModel = "embedding-model",
                Timeout = TimeSpan.FromSeconds(30),
                Dimension = 3,
                BatchSize = 2
            },
            OllamaOptions = new() { Host = new Uri("http://localhost:11434"), LlmModel = "chat-model", Timeout = TimeSpan.FromSeconds(30) },
            FileLoadOptions = new()
        }));
        return services;
    }
}
