namespace Ragnar.Abstractions.Contracts;

public interface IStreamingResponseWriter : IDisposable
{
    Task WriteChunkAsync(ReadOnlyMemory<char> chunk, CancellationToken ct);
    Task FlushAndSaveAsync(string outputPath, CancellationToken ct);
}

