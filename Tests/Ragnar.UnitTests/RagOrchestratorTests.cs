namespace Ragnar.Tests;

public sealed class RagOrchestratorTests
{
    private readonly Mock<ILogger<RagOrchestrator>> _loggerMock = new();
    private readonly Mock<IOutputWriter> _writerMock = new();
    private readonly RagnarConfig _config = new RagnarConfig
    {
        ApplicationOptions = new() { SourceDirectory = Path.GetTempPath(), VectorStoreName = "TestStore", IncludeOriginalPrompt = true },
        GenerationOptions = new() { Temperature = 0.7f },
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
    };
    private readonly Mock<IRagPromptBuilder> _builderMock = new();
    private readonly Mock<IResponseWriter> _saveMock = new();
    private readonly Mock<IOllamaClientFactory> _factoryMock = new();
    private readonly Mock<IOllamaGenerationService> _genMock = new();
    private readonly Mock<IChatPromptProvider> _promptProviderMock = new();
    private readonly RagOrchestrator _sut;

    public RagOrchestratorTests()
    {
        var client = new Mock<IOllamaApiClient>();
        client.SetupGet(c => c.SelectedModel).Returns("chat-model");
        _factoryMock.Setup(f => f.GetClient(OllamaServiceType.Ollama)).Returns(client.Object);
        _promptProviderMock.SetupGet(p => p.System).Returns("System instructions");
        _saveMock.Setup(s => s.WriteResponseAsync(It.IsAny<ResponseRecord>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("response.md");

        _sut = new(_loggerMock.Object, _writerMock.Object, Microsoft.Extensions.Options.Options.Create(_config),
                   _promptProviderMock.Object,
                   _builderMock.Object, _saveMock.Object, _factoryMock.Object, _genMock.Object);
    }

    [Fact]
    public async Task ExecuteAsyncShouldBuildPromptAndGenerateResponse()
    {
        var question = new Question(true, "Test Q", "test.cs", QuestionCategory.Other);
        const string contextText = "Relevant code snippet";
        _builderMock.Setup(x => x.WithQuestion(question)).Returns(_builderMock.Object);
        _builderMock.Setup(x => x.WithContext(contextText)).Returns(_builderMock.Object);
        _builderMock.Setup(x => x.Build()).Returns("Final Prompt");
        _genMock.Setup(x => x.GenerateResponse(It.IsAny<GenerateRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("LLM Response");

        await _sut.ExecuteAsync(question, contextText, CancellationToken.None);

        _builderMock.Verify(x => x.Build(), Times.Once);
        _genMock.Verify(x => x.GenerateResponse(
            It.Is<GenerateRequest>(r => r.Prompt == "Final Prompt" && r.Model == "chat-model" && r.Options.Temperature == 0.7f),
            It.IsAny<CancellationToken>()), Times.Once);
        _saveMock.Verify(x => x.WriteResponseAsync(It.Is<ResponseRecord>(r =>
            r.Answer.StartsWith("LLM Response", StringComparison.Ordinal)
            && r.Answer.Contains("[Original Prompt]", StringComparison.OrdinalIgnoreCase)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsyncShouldAppendOriginalPromptWhenConfigured()
    {
        var question = new Question(true, "Test Q", "test.cs", QuestionCategory.Other);
        const string contextText = "Relevant context";
        _builderMock.Setup(x => x.WithQuestion(question)).Returns(_builderMock.Object);
        _builderMock.Setup(x => x.WithContext(contextText)).Returns(_builderMock.Object);
        _builderMock.Setup(x => x.Build()).Returns("Final Prompt");
        _genMock.Setup(x => x.GenerateResponse(It.IsAny<GenerateRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("Response");

        await _sut.ExecuteAsync(question, contextText, CancellationToken.None);

        var record = Assert.IsType<ResponseRecord>(_saveMock.Invocations[0].Arguments[0]);
        Assert.Contains("Response", record.Answer, StringComparison.Ordinal);
        Assert.Contains("[Original Prompt]", record.Answer, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("System instructions", record.Answer, StringComparison.Ordinal);
    }
}
