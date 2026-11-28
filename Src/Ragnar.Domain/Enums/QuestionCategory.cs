namespace Ragnar.Domain.Enums;

/// <summary>Represents categories for plugin questions.</summary>
public enum QuestionCategory
{
    /// <summary>Relates to performance optimization issues.</summary>
    Performance,

    /// <summary>Relates to security vulnerabilities or practices.</summary>
    Security,

    /// <summary>Relates to code refactoring suggestions.</summary>
    Refactor,

    /// <summary>General-purpose category for undefined topics.</summary>
    Other,

    /// <summary>General, non-specific plugin-related questions.</summary>
    General,
    /// <summary>Relates to logging configuration or practices.</summary>
    Logging,
    /// <summary>Relates to editor settings or plugins.</summary>
    Editor,
    /// <summary>Relates to testing strategies or frameworks.</summary>
    Testing,
    /// <summary>Relates to XML documentation or processing.</summary>
    XML,

    /// <summary>Relates to raw XML documentation output or processing.</summary>
    XmlRaw,

    /// <summary>Relates to modernizing legacy code patterns.</summary>
    Modernization,
    /// <summary>Relates to questions about plugins or plugin development.</summary>
    Plugin,

    /// <summary>Relates to diagrams or diagram-based elements.</summary>
    Diagram,

    /// <summary>Indicates a question or response whose category could not be determined.</summary>
    Uncategorized,

    /// <summary>Relates to summaries or condensed descriptions of content.</summary>
    Summary,

    /// <summary>Relates to plans or proposed implementation approaches.</summary>
    Plan
}
