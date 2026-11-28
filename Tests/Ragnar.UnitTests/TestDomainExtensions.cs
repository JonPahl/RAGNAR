namespace Ragnar.Tests;

public static class TestDomainExtensions
{
    // C# 14 Extension Property for cleaner metric assertions in tests
    extension(StageExecutionContext<object> ctx)
    {
        public string MetricSummary => $"Name={ctx.Metric?.StageName}, Success={ctx.Metric?.Success}, Errors={ctx.Metric?.Error ?? "none"}";
    }

    // C# 14 Extension Property with in-modifier lambda usage for performance
    extension(IList<CodeDocument> docs)
    {
        public int CountContaining(string keyword) => docs.Count(d => d.Code.Contains(keyword, System.StringComparison.OrdinalIgnoreCase));

        public void GetUniquePaths(out HashSet<string> paths)
        {
            paths = [.. docs.Select(static d => d.FilePath).Distinct()];
        }
    }

    // Simplified assertion helper leveraging C# 14 lambda modifiers
    extension(string actual)
    {
        public bool MatchesPattern(in string pattern, System.Text.RegularExpressions.RegexOptions options = default)
            => System.Text.RegularExpressions.Regex.IsMatch(actual, pattern, options);
    }
}
