using System.Collections.ObjectModel;

namespace Ragnar.Tests;

public sealed class DomainCoverageTests
{
    [Theory]
    [InlineData(QuestionCategory.Performance)]
    [InlineData(QuestionCategory.Security)]
    [InlineData(QuestionCategory.Refactor)]
    [InlineData(QuestionCategory.Other)]
    [InlineData(QuestionCategory.General)]
    [InlineData(QuestionCategory.Logging)]
    [InlineData(QuestionCategory.Editor)]
    [InlineData(QuestionCategory.Testing)]
    [InlineData(QuestionCategory.XML)]
    [InlineData(QuestionCategory.XmlRaw)]
    [InlineData(QuestionCategory.Modernization)]
    [InlineData(QuestionCategory.Plugin)]
    [InlineData(QuestionCategory.Diagram)]
    [InlineData(QuestionCategory.Uncategorized)]
    [InlineData(QuestionCategory.Summary)]
    [InlineData(QuestionCategory.Plan)]
    public void QuestionCategoryMembersRoundTripThroughEnum(QuestionCategory category)
    {
        Assert.True(Enum.IsDefined(category));
        Assert.Equal(category, Enum.Parse<QuestionCategory>(category.ToString()));
    }

    [Fact]
    public void QuestionFactoriesCreateExpectedStates()
    {
        var active = Question.IsActive("Active question", "active.md", QuestionCategory.Testing);
        var disabled = Question.IsDisabled("Disabled question", "disabled.md", QuestionCategory.Security);

        Assert.True(active.IsEnabled);
        Assert.False(disabled.IsEnabled);
        Assert.Equal("Testing", active.Category.ToString());
        Assert.Equal("### <span style=\"color:darkblue;\">Testing</span> Active question", active.MarkdownHeader);
    }

    [Fact]
    public void QuestionFactoriesRejectBlankRequiredText()
    {
        Assert.ThrowsAny<Exception>(() => Question.IsActive(" ", "question.md", QuestionCategory.General));
        Assert.ThrowsAny<Exception>(() => Question.IsActive("Question", " ", QuestionCategory.General));
    }

    [Fact]
    public void QuestionValidatorRejectsInvalidQuestions()
    {
        var validator = new QuestionValidator();

        var emptyText = validator.Validate(new Question(true, "", "question.md", QuestionCategory.General));
        var emptyFilename = validator.Validate(new Question(true, "Question", "", QuestionCategory.General));

        Assert.False(emptyText.IsValid);
        Assert.False(emptyFilename.IsValid);
    }

    [Fact]
    public void CodeDocumentAsPointAndDictionaryAreDeterministic()
    {
        var document = new CodeDocument
        {
            FileName = "Example.cs",
            FilePath = "/src/Example.cs",
            ElementType = "Method",
            ElementName = "Run",
            Code = "void Run() {}",
            Comment = "/// <summary>Runs.</summary>",
            CommentLength = 31,
            Category = null,
            ContentHash = "abc"
        };

        var first = document.AsPoint();
        var second = document.AsPoint();

        Assert.Equal(first, second);
    }

    [Fact]
    public void EmbeddingContextInitializesDefaultsAndAcceptsState()
    {
        var context = new EmbeddingContext
        {
            SourceDirectory = "C:/src",
            DiscoveredFiles = ["A.cs", "B.cs"],
            SkippedCount = 2,
            TotalElapsed = TimeSpan.FromSeconds(3),
            CategoryFilter = QuestionCategory.XmlRaw
        };

        Assert.Equal("C:/src", context.SourceDirectory);
        Assert.Equal(2, context.DiscoveredFiles.Count);
        Assert.Equal(2, context.SkippedCount);
        Assert.Equal(TimeSpan.FromSeconds(3), context.TotalElapsed);
        Assert.Equal(QuestionCategory.XmlRaw, context.CategoryFilter);

        var empty = new EmbeddingContext();
        Assert.Empty(empty.DiscoveredFiles);
        Assert.Empty(empty.Documents);
    }

    [Fact]
    public void EmbeddingDataAndResponseRecordCreateExpectedValues()
    {
        var points = new ReadOnlyCollection<PointStruct>([]);
        var data = new EmbeddingData(points);
        var question = Question.IsActive("Question", "question.md", QuestionCategory.Summary);
        var response = new ResponseRecord(question, "Answer", "00:01");
        var summary = ResponseRecord.FromSummary("Summary", "summary.md", QuestionCategory.Summary);

        Assert.Empty(data.Points);
        Assert.Equal("Answer", response.Answer);
        Assert.Equal("Summary", summary.Answer);
        Assert.Equal("Summary", summary.Question.Text);
        Assert.Empty(summary.ElapsedTime);
    }

    [Fact]
    public void FileLoadOptionsValidateEligibilityAndErrors()
    {
        var options = new FileLoadOptions
        {
            AllowedExtensions = [".cs", ".md"],
            ExcludedFiles = ["global.json"],
            ExcludedDirectories = ["bin", "obj"]
        };

        Assert.True(options.IsEligible(new FileInfo("C:/src/App.cs")));
        Assert.False(options.IsEligible(new FileInfo("C:/src/App.txt")));
        Assert.False(options.IsEligible(new FileInfo("C:/src/bin/App.cs")));
        Assert.False(options.IsEligible(new FileInfo("C:/src/global.json")));
        Assert.Empty(options.Validate());

        var invalid = new FileLoadOptions
        {
            AllowedExtensions = ["cs", ""],
            ExcludedFiles = [""],
            ExcludedDirectories = ["some/path"]
        };

        Assert.Equal(4, invalid.Validate().Count);
    }

    [Fact]
    public void GenerationOptionsExposeDefaults()
    {
        var options = new GenerationOptions();

        Assert.Equal(32_768, options.MaxTokens);
        Assert.Equal(65_536, options.ContextWindow);
        Assert.Equal(8, options.ThreadCount);
        Assert.Equal(0.2f, options.Temperature);
        Assert.Equal(1.02f, options.RepeatPenalty);
    }

    [Fact]
    public void OllamaOptionsValidatorChecksEndpointModelAndTimeout()
    {
        var validator = new OllamaOptionsValidator();

        var valid = validator.Validate(new OllamaOptions
        {
            Host = new Uri("http://localhost:11434"),
            LlmModel = "llama3",
            Timeout = TimeSpan.FromMinutes(1)
        });

        var invalid = validator.Validate(new OllamaOptions
        {
            Host = new Uri("ftp://localhost"),
            LlmModel = "",
            Timeout = TimeSpan.Zero
        });

        Assert.True(valid.IsValid);
        Assert.False(invalid.IsValid);
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(OllamaOptions.Host));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(OllamaOptions.LlmModel));
        Assert.Contains(invalid.Errors, error => error.PropertyName == nameof(OllamaOptions.Timeout));
    }

    [Fact]
    public void OllamaClientOptionsAndApplicationOptionsPreserveConfiguredValues()
    {
        var ollama = new OllamaClientOptions
        {
            ServiceType = OllamaServiceType.Embedding,
            ModelOverride = "nomic-embed-text",
            Temperature = 0,
            MaxTokens = 512,
            ContextWindow = 4096,
            UseFunctionInvocation = false,
            UseStreaming = false,
            Url = new Uri("http://localhost:11434"),
            Timeout = TimeSpan.FromSeconds(30)
        };

        var application = new ApplicationOptions
        {
            SourceDirectory = "C:/src",
            VectorStoreName = "ragnar",
            PageSize = 25,
            IncludeOriginalPrompt = true,
            CategoriesToProcess = [QuestionCategory.Testing],
            OutputFolder = "Reports"
        };

        Assert.Equal(OllamaServiceType.Embedding, ollama.ServiceType);
        Assert.Equal("nomic-embed-text", ollama.ModelOverride);
        Assert.Equal(TimeSpan.FromSeconds(30), ollama.Timeout);
        Assert.Equal("C:/src", application.SourceDirectory);
        Assert.Equal("ragnar", application.VectorStoreName);
        Assert.Equal(25u, application.PageSize);
        Assert.Contains(QuestionCategory.Testing, application.CategoriesToProcess!);
    }

    [Fact]
    public void EmbeddingOptionsValidatorRejectsZeroBatchSize()
    {
        var validator = new Ragnar.Domain.Validation.EmbeddingOptionsValidator();
        var result = validator.Validate(new EmbeddingOptions
        {
            Host = new Uri("http://localhost:11434"),
            EmbeddingModel = "nomic-embed-text",
            Timeout = TimeSpan.FromSeconds(30),
            Dimension = 768,
            BatchSize = 0
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void RagnarConfigValidatorRejectsInvalidChildOptions()
    {
        var config = new RagnarConfig
        {
            ApplicationOptions = new ApplicationOptions
            {
                SourceDirectory = "C:/src",
                VectorStoreName = "ragnar"
            },
            GenerationOptions = new GenerationOptions(),
            EmbeddingOptions = new EmbeddingOptions
            {
                Host = new Uri("http://localhost:11434"),
                EmbeddingModel = "nomic-embed-text",
                Timeout = TimeSpan.FromSeconds(30),
                Dimension = 768,
                BatchSize = 0
            },
            OllamaOptions = new OllamaOptions
            {
                Host = new Uri("ftp://localhost"),
                LlmModel = "",
                Timeout = TimeSpan.Zero
            },
            FileLoadOptions = new FileLoadOptions()
        };

        var validator = new Ragnar.Domain.Validation.RagnarConfigValidator(
            new Ragnar.Domain.Validation.EmbeddingOptionsValidator(),
            new OllamaOptionsValidator());

        Assert.False(validator.Validate(config).IsValid);
    }
}
