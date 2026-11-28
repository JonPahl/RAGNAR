namespace Ragnar.Domain.Models;

/// <summary>Shared context that flows through the question-execution pipeline.</summary>
/// <example><![CDATA[await runner.ExecuteAsync(new QuestionPipelineContext(), ct);]]></example>
public class QuestionPipelineContext
{
    private IReadOnlyList<Question>? _questions;

    /// <summary>Loaded and filtered questions (populated by <see cref="QuestionLoadStage"/>).</summary>
    /// <returns>A read-only list of loaded questions, or null before load.</returns>
    /// <example><![CDATA[var q = ctx.Questions;]]></example>
    public IReadOnlyList<Question>? Questions => _questions;

    /// <summary>Called exclusively by <see cref="QuestionLoadStage"/>. </summary>
    /// <param name="questions">The filtered list of questions to store.</param>
    /// <returns>Void; mutates internal state.</returns>
    /// <example><![CDATA[ctx.SetLoadedQuestions(loadedQuestions);]]></example>
    public void SetLoadedQuestions(IReadOnlyList<Question> questions) => _questions = questions;

    /// <summary>Gets accumulated LLM responses keyed by question GUID.</summary>
    /// <returns>A thread-safe dictionary mapping question IDs to answer strings.</returns>
    /// <example><![CDATA[string a = ctx.Answers[qid];]]></example>
    public ConcurrentDictionary<Guid, string> Answers { get; } = new();

    /// <summary>Gets per-question wall-clock execution timings keyed by GUID.</summary>
    /// <returns>A thread-safe dictionary mapping question IDs to their elapsed durations.</returns>
    /// <example><![CDATA[TimeSpan t = ctx.QuestionTimings[qid];]]></example>
    public ConcurrentDictionary<Guid, TimeSpan> QuestionTimings { get; } = new();
}
