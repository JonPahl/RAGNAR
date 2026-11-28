namespace Ragnar.Questions.Filters;

/// <summary>Filters XML comments based on size and content rules.</summary>
/// <remarks>Excludes test-related categories and correct length comments below threshold.</remarks>
/// <example><![CDATA[var f = strategy.CreateFilter(50);]]></example>

public sealed class XmlCommentFilterStrategy(ILogger logger)
    : IFilterStrategy
{
    /// <summary>Gets the specific question category that this filter strategy targets.</summary>
    /// <returns>The <see cref="QuestionCategory"/> enum value this strategy handles.</returns>
    /// <example><![CDATA[QuestionCategory cat = strategy.SupportedCategory;]]></example>
    public QuestionCategory SupportedCategory => QuestionCategory.XML;

    /// <summary>Creates a filter to exclude non-empty XML comments based on size.</summary>
    /// <remarks>A filter that excludes comments longer than the specified threshold.</remarks>
    /// <param name="sizeThreshold">The minimum element size threshold.</param>
    /// <returns>The configured filter instance.</returns>
    /// <example><![CDATA[var f = strategy.CreateFilter(50);]]></example>
    public Filter CreateFilter(int sizeThreshold)
    {
        logger.LogDebug("Creating XML comment filter with size threshold {Threshold}", sizeThreshold);

        var filter = new QdrantFilterBuilder()
            .AddRange("CommentLength", sizeThreshold)
            .AddExceptKeywords("Category", "Test", "Tests", "Testing")
            .Build();

        logger.LogDebug("XML comment filter built: {MustCount} must, {MustNotCount} mustNot conditions",
            filter.Must?.Count ?? 0, filter.MustNot?.Count ?? 0);
        return filter;
    }
}
