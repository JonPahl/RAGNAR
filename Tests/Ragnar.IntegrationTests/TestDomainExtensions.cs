namespace Ragnar.IntegrationTests;

/// <summary>
/// Demonstrates C# 14 Extension Members and simple lambda parameter modifiers in test context.
/// </summary>
public static class TestDomainExtensions
{
    // C# 14 Extension Property & Method syntax
    extension(IReadOnlyList<CodeDocument> docs)
    {
        /// <summary>Returns true if at least one document contains code payload.</summary>
        public bool HasNonEmptyPayload => docs.Any(static d => !string.IsNullOrWhiteSpace(d.Code));

        /// <summary>Demonstrates 'in' modifier for read-only parameter in LINQ to avoid allocations.</summary>
        public int CountByKeyword(string keyword)
        {
            var x = docs.Count(d => d.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            return x;
            /*            return docs.Count(static (d, kw) => d.Code.Contains(kw, StringComparison.OrdinalIgnoreCase), keyword);*/
        }

        /// <summary>Demonstrates 'out' modifier for multi-return assertion helpers.</summary>
        public void ExtractMetadata(out HashSet<string> classNames, out HashSet<string> files)
        {
            classNames = [.. docs.Where(static d => !string.IsNullOrWhiteSpace(d.ElementName))
                           .Select(static d => d.ElementName!)];
            files = [.. docs.Select(static d => Path.GetFileName(d.FilePath)).Distinct()];
        }
    }

    extension(StageExecutionContext<object> ctx)
    {
        /// <summary>Formats metric summary for concise xUnit assertions.</summary>
        public string MetricSummary => $"Name={ctx.Metric?.StageName}, Success={ctx.Metric?.Success}";
    }

    extension(string text)
    {
        /// <summary>Checks case-insensitive containment without allocating spans unnecessarily.</summary>
        public bool ContainsIgnoreCase(in string value) =>
            text.Contains(value, StringComparison.OrdinalIgnoreCase);
    }
}
