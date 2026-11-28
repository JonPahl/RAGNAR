namespace Ragnar.Tests;

public sealed class UncoveredPublicMethodsTests
{
    [Fact]
    public void QuestionBuilderBuildsActiveConfiguredQuestion()
    {
        var result = new QuestionBuilder()
            .WithText("  Explain this code  ")
            .WithFileName("  \"Program.cs\"  ")
            .SetCategory(QuestionCategory.Performance)
            .AsActive()
            .Build();

        Assert.True(result.IsEnabled);
        Assert.Equal("Explain this code", result.Text);
        Assert.Equal("Program.cs", result.Filename);
        Assert.Equal(QuestionCategory.Performance, result.Category);
    }

    [Fact]
    public void QuestionBuilderCanBuildInactiveQuestionAndRetainCategory()
    {
        var result = new QuestionBuilder()
            .SetCategory(QuestionCategory.Security)
            .SetCategory(null)
            .AsInactive()
            .WithText("Question")
            .WithFileName("security.md")
            .Build();

        Assert.False(result.IsEnabled);
        Assert.Equal(QuestionCategory.Security, result.Category);
    }

    [Fact]
    public void QuestionBuilderRejectsMissingRequiredFields()
    {
        Assert.ThrowsAny<ArgumentException>(() => new QuestionBuilder().WithFileName("file.cs").Build());
        Assert.ThrowsAny<ArgumentException>(() => new QuestionBuilder().WithText("Question").Build());
    }

    [Fact]
    public void LoadQuestionCategoriesReturnsEveryEnumValue()
    {
        var result = LoadQuestionCategories.All();

        Assert.Equal(Enum.GetValues<QuestionCategory>().Length, result.Count);
        Assert.All(Enum.GetValues<QuestionCategory>(), category => Assert.Contains(category, result));
    }

    [Fact]
    public void PromptTemplateProviderFormatsTemplateAndSystemPrompt()
    {
        var provider = new Ragnar.Services.PromptTemplateProvider();

        var result = provider.GetTemplate("class A {}", "Explain this class");

        Assert.Contains("class A {}", result, StringComparison.Ordinal);
        Assert.Contains("Question: Explain this class", result, StringComparison.Ordinal);
        Assert.Contains("expert senior .NET 10 developer", provider.System, StringComparison.Ordinal);
    }

    [Fact]
    public void QdrantFilterBuilderShouldAndNullConditionsPopulateCorrectSets()
    {
        var builder = new QdrantFilterBuilder()
            .AddShouldMatch("Category", "XML")
            .AddIsNull("Comment")
            .AddIsNotNull("SourceFile");

        var filter = builder.Build();

        Assert.NotEmpty(filter.Should);
        Assert.NotEmpty(filter.Must);
        Assert.NotEmpty(filter.MustNot);
    }

    [Fact]
    public void QdrantFilterBuilderTryBuildReturnsFalseForEmptyBuilder()
    {
        var builder = new QdrantFilterBuilder();

        Assert.False(builder.TryBuild(out var filter));
        Assert.Null(filter);
    }

    [Fact]
    public void QdrantFilterBuilderTryBuildReturnsComposedFilter()
    {
        var builder = new QdrantFilterBuilder().AddMustMatch("Category", "XML");

        Assert.True(builder.TryBuild(out var filter));
        Assert.NotEmpty(filter.Must);
    }

    [Fact]
    public void QdrantFilterBuilderClearAndToStringResetState()
    {
        var builder = new QdrantFilterBuilder()
            .AddMustMatch("Category", "XML")
            .AddMustNotMatch("Category", "Testing")
            .AddShouldMatch("Category", "General");

        Assert.Equal("QdrantFilterBuilder[must:1 mustNot:1 should:1]", builder.ToString());

        builder.Clear();

        Assert.True(builder.IsEmpty);
        Assert.Equal("QdrantFilterBuilder[must:0 mustNot:0 should:0]", builder.ToString());
        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Fact]
    public void PipelineBuilderClearStagesAndStageNamesWork()
    {
        var stage = new Mock<IPipelineStage<PipelineTestContext>>();
        stage.Setup(s => s.Name).Returns("One");
        var builder = new PipelineBuilder<PipelineTestContext>(Mock.Of<ILogger>()).AddStage(stage.Object);

        Assert.Equal(["One"], builder.StageNames);
        Assert.Same(builder, builder.RemoveStage("One"));
        Assert.Empty(builder.StageNames);
        Assert.Same(builder, builder.ClearStages());
        Assert.Empty(builder.StageNames);
    }

    [Fact]
    public void OllamaChatClientBuilderForServiceAndWithOptionsReturnConfiguredBuilders()
    {
        var baseBuilder = new OllamaChatClientBuilder();

        var byService = baseBuilder.ForService(OllamaServiceType.Embedding);
        var withOptions = baseBuilder.WithOptions(new OllamaClientOptions
        {
            ServiceType = OllamaServiceType.Ollama,
            Url = new Uri("http://localhost:11434"),
            Timeout = TimeSpan.FromSeconds(20)
        });

        Assert.NotNull(byService);
        Assert.NotNull(withOptions);
    }

    [Fact]
    public void OllamaChatClientConfiguredBuilderAppliesAllOptionsAndBuildsClient()
    {
        var configured = new OllamaChatClientBuilderConfigured(new OllamaClientOptions
        {
            Url = new Uri("http://localhost:11434"),
            Timeout = TimeSpan.FromMinutes(1),
            UseFunctionInvocation = false,
            UseStreaming = false
        });

        var client = configured
            .WithModel("llama3")
            .WithUrl("http://127.0.0.1:11434")
            .WithTimeout(TimeSpan.FromSeconds(30))
            .WithTemperature(0.25)
            .WithMaxTokens(512)
            .WithContextWindow(4096)
            .WithFunctionInvocation()
            .WithStreaming()
            .WithMiddleware(static next => next)
            .Build();

        Assert.NotNull(client);
    }

    [Fact]
    public void OllamaChatClientConfiguredBuilderAcceptsUriOverload()
    {
        var uri = new Uri("http://localhost:11434");
        var configured = new OllamaChatClientBuilderConfigured(new OllamaClientOptions
        {
            Url = uri,
            Timeout = TimeSpan.FromMinutes(1)
        });

        var result = configured.WithUrl(uri);

        Assert.Same(configured, result);
    }

    [Fact]
    public void QuestionAggregatorGetCategoriesBuildAndClearWork()
    {
        var source = new Mock<IQuestionSource>();
        var loader = new Mock<IQuestionCatalogLoader>();
        loader.Setup(x => x.LoadQuestions(true, It.IsAny<HashSet<QuestionCategory>>()))
            .Returns([
                Question.IsActive("Zulu", "z.md", QuestionCategory.Testing),
                Question.IsDisabled("Disabled", "a.md", QuestionCategory.Security),
                Question.IsActive("Alpha", "a.md", QuestionCategory.Testing)
            ]);

        var config = new RagnarConfig
        {
            ApplicationOptions = new ApplicationOptions
            {
                SourceDirectory = "C:/src",
                VectorStoreName = "test",
                CategoriesToProcess = [QuestionCategory.Testing]
            },
            GenerationOptions = new GenerationOptions(),
            EmbeddingOptions = new EmbeddingOptions
            {
                Host = new Uri("http://localhost:6334"),
                EmbeddingModel = "test",
                Timeout = TimeSpan.FromSeconds(30),
                Dimension = 768,
                BatchSize = 16
            },
            OllamaOptions = new OllamaOptions
            {
                Host = new Uri("http://localhost:11434"),
                LlmModel = "test",
                Timeout = TimeSpan.FromSeconds(30)
            },
            FileLoadOptions = new FileLoadOptions()
        };

        var aggregator = new QuestionAggregator(
            source.Object,
            loader.Object,
            new QuestionBuilder(),
            Microsoft.Extensions.Options.Options.Create(config));

        Assert.Same(aggregator, aggregator.GetCategories());

        var result = aggregator.Build();

        Assert.Equal(2, result.Count);
        Assert.Equal("a.md", result[0].Filename);
        Assert.Equal("z.md", result[1].Filename);
        Assert.True(aggregator.Clear());
        Assert.False(aggregator.Clear());
        Assert.Throws<InvalidOperationException>(() => aggregator.Build());
    }

    [Fact]
    public void QuestionAggregatorFilteredByCategoryReplacesQuestionSet()
    {
        var source = new Mock<IQuestionSource>();
        var loader = new Mock<IQuestionCatalogLoader>();
        loader.Setup(x => x.LoadQuestions(true, It.IsAny<HashSet<QuestionCategory>>()))
            .Returns([
                Question.IsActive("Test", "test.md", QuestionCategory.Testing),
                Question.IsActive("Security", "security.md", QuestionCategory.Security)
            ]);

        var config = new RagnarConfig
        {
            ApplicationOptions = new ApplicationOptions
            {
                SourceDirectory = "C:/src",
                VectorStoreName = "test",
                CategoriesToProcess = [QuestionCategory.Security]
            },
            GenerationOptions = new GenerationOptions(),
            EmbeddingOptions = new EmbeddingOptions
            {
                Host = new Uri("http://localhost:6334"),
                EmbeddingModel = "test",
                Timeout = TimeSpan.FromSeconds(30),
                Dimension = 768,
                BatchSize = 16
            },
            OllamaOptions = new OllamaOptions
            {
                Host = new Uri("http://localhost:11434"),
                LlmModel = "test",
                Timeout = TimeSpan.FromSeconds(30)
            },
            FileLoadOptions = new FileLoadOptions()
        };

        var aggregator = new QuestionAggregator(
            source.Object,
            loader.Object,
            new QuestionBuilder(),
            Microsoft.Extensions.Options.Options.Create(config));

        aggregator.GetCategories();
        aggregator.FilteredByCategory();

        var result = aggregator.Build();

        Assert.Single(result);
        Assert.Equal(QuestionCategory.Security, result[0].Category);
    }

    [Fact]
    public async Task QuestionAggregatorGetCsvFileLoadsAndSortsQuestions()
    {
        var tempFile = Path.GetTempFileName();
        await File.WriteAllTextAsync(tempFile, "unused", TestContext.Current.CancellationToken);

        var source = new Mock<IQuestionSource>();
        source.Setup(x => x.LoadQuestionsAsync(tempFile, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                Question.IsActive("Zulu", "z.md", QuestionCategory.Testing),
                Question.IsActive("Alpha", "a.md", QuestionCategory.Security)
            ]);

        var config = new RagnarConfig
        {
            ApplicationOptions = new ApplicationOptions
            {
                SourceDirectory = "C:/src",
                VectorStoreName = "test",
                CategoriesToProcess = []
            },
            GenerationOptions = new GenerationOptions(),
            EmbeddingOptions = new EmbeddingOptions
            {
                Host = new Uri("http://localhost:6334"),
                EmbeddingModel = "test",
                Timeout = TimeSpan.FromSeconds(30),
                Dimension = 768,
                BatchSize = 16
            },
            OllamaOptions = new OllamaOptions
            {
                Host = new Uri("http://localhost:11434"),
                LlmModel = "test",
                Timeout = TimeSpan.FromSeconds(30)
            },
            FileLoadOptions = new FileLoadOptions()
        };

        var aggregator = new QuestionAggregator(
            source.Object,
            Mock.Of<IQuestionCatalogLoader>(),
            new QuestionBuilder(),
            Microsoft.Extensions.Options.Options.Create(config));

        await aggregator.GetCsvFileAsync(tempFile, CancellationToken.None);
        var result = aggregator.Build();

        Assert.Equal(2, result.Count);
        Assert.Equal("a.md", result[0].Filename);

        File.Delete(tempFile);
    }

    [Fact]
    public async Task VectorStoreInitStageExecutesSetupAndWritesStatus()
    {
        var setup = new Mock<IVectorSetup>();
        var writer = new Mock<IOutputWriter>();
        var stage = new VectorStoreInitStage(setup.Object, writer.Object);

        Assert.Equal("Setup Qdrant Vector Store", stage.Name);
        Assert.NotNull(stage.RetryPolicy);
        Assert.True(stage.ShouldRun(new EmbeddingContext()));

        await stage.ExecuteAsync(new EmbeddingContext(), CancellationToken.None);

        setup.Verify(s => s.EnsureCollectionExistsAsync(It.IsAny<CancellationToken>()), Times.Once);
        writer.Verify(w => w.MarkupLine(" ☑  Knowledge base populated.", It.IsAny<Style>()), Times.Once);
    }
}
