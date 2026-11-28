// =========================================================
// FILE: Ragnar.Tests/Services & Core Unit Tests
// TARGET: .NET 10 / C# 14 | xUnit 3 + Moq 5
// =========================================================
namespace Ragnar.Tests;
// Helper record for testing context flow (matches provided code)
public sealed record PipelineTestContext
{
    public int Counter { get; set; }
};
