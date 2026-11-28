namespace Ragnar.Core;

public sealed class StreamingResponseBuffer
    : IStreamingResponseWriter
{
    //todo: How do I use this class along with existing ollama response calls?

    private readonly ConcurrentQueue<ReadOnlyMemory<char>> _buffer = new();
    private readonly SemaphoreSlim _flushGate = new(1, 1);
    private volatile bool _isClosed;

    public async Task WriteChunkAsync(ReadOnlyMemory<char> chunk, CancellationToken ct)
    {
        if (_isClosed) throw new InvalidOperationException("Writer is closed.");

        Action<ReadOnlyMemory<char>> enqueue = mem => _buffer.Enqueue(mem);
        enqueue.Invoke(chunk);
    }

    public async Task FlushAndSaveAsync(string outputPath, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (_buffer.IsEmpty) return;

        await _flushGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            using var writer = File.CreateText(outputPath);
            while (_buffer.TryDequeue(out var chunk))
            {
                await writer.WriteAsync(chunk, ct)
                    .ConfigureAwait(false);
            }

            await writer.FlushAsync(ct).ConfigureAwait(false);
        }
        finally { _flushGate.Release(); }

        _buffer.Clear();
    }

    public void Dispose()
    {
        _isClosed = true;
        _buffer.Clear();
    }
}
