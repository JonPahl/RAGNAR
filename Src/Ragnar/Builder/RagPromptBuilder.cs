namespace Ragnar.Builder;

/// <summary>Builds a structured Retrieval-Augmented Generation (RAG) prompt from a question and retrieved context. </summary>
public class RagPromptBuilder : IRagPromptBuilder
{
    /// <summary>The text of the question being built.</summary>
    private string QuestionText { get; set; } = "";

    /// <summary>Gets or sets the retrieved context used to ground the AI model's response.</summary>
    /// <returns>The source material string, defaulting to an empty string if unset.</returns>
    /// <example><![CDATA[string c = builder.ContextText;]]></example>
    private string ContextText { get; set; } = "";

    /// <summary>Adds a question to the prompt builder, updating the internal state with the provided question's text.</summary>
    /// <param name="question">The question to add.</param>
    /// <returns>This instance for method chaining.</returns>
    public IRagPromptBuilder WithQuestion(Question question)
    {
        Guard.Against.Null(question);
        Guard.Against.NullOrWhiteSpace(question.Text);
        QuestionText = question.Text;
        return this;
    }

    /// <summary>Sets the retrieved context used to ground the answer.</summary>
    /// <param name="context">Text containing relevant source material.</param>
    /// <returns>This instance for method chaining.</returns>
    public IRagPromptBuilder WithContext(string context)
    {
        ContextText = context;
        return this;
    }

    /// <summary>Builds the Rag prompt as a string, incorporating the context and question text.</summary>
    /// <returns>The constructed Rag prompt.</returns>
    public string Build()
    {
        return $$"""
          Context:
          {{ContextText}}

          Question:
          {{QuestionText}}

          Answer:
          """;
    }
}
