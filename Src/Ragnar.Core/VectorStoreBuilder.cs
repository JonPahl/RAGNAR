namespace Ragnar.Core;

/// <summary>Builds and manages a Qdrant vector store collection with indices.</summary>
/// <remarks>Ensures collection existence, creates it if absent, and generates payload indices.</remarks>
/// <example><![CDATA[await new VectorStoreBuilder(log, opts, qdrant).BuildAsync(ct);]]></example>
public sealed class VectorStoreBuilder(
    ILogger logger,
    IOptions<RagnarConfig> options,
    IQdrantClient qdrant)
    : IVectorStoreBuilder
{
    private readonly ILogger _logger = Guard.Against.Null(logger);
    private readonly IQdrantClient _qdrant = Guard.Against.Null(qdrant);

    private bool _exists;

    public string VectorStoreName { get; init; } = Guard.Against.NullOrEmpty(options.Value.ApplicationOptions.VectorStoreName);

    public ulong Dimension { get; init; } =
    options.Value.EmbeddingOptions.Dimension;
    public async Task<IVectorStoreBuilder> EnsureExistsAsync(CancellationToken ct)
    {
        _exists = await _qdrant.CollectionExistsAsync(VectorStoreName, ct).ConfigureAwait(false);

        if (!_exists)
        {
            await CreateAsync(ct).ConfigureAwait(false);
            _logger.LogInformation("Collection {Name} created.", VectorStoreName);
        }
        return this;
    }

    public async Task<IVectorStoreBuilder> CreateAsync(CancellationToken cancellationToken)
    {
        await _qdrant.CreateCollectionAsync(
                VectorStoreName,
                new VectorParams { Size = Dimension, Distance = Distance.Cosine },
                cancellationToken: cancellationToken).ConfigureAwait(false);
        _exists = true;

        return this;
    }

    public async Task<IVectorStoreBuilder> MakeIndexAsync(
        string indexName,
        PayloadSchemaType schemaType,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Guard.Against.NullOrEmpty(indexName);
        Guard.Against.Null(schemaType);

        var collectionInfo = await _qdrant
            .GetCollectionInfoAsync(VectorStoreName, cancellationToken)
            .ConfigureAwait(false);

        var indexExists = collectionInfo.PayloadSchema.ContainsKey(indexName);

        if (!indexExists)
        {
            await _qdrant.CreatePayloadIndexAsync(
                    VectorStoreName, indexName, schemaType, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        return this;
    }

    public async Task<IVectorStoreBuilder> MakeIndexesAsync(
        IEnumerable<(string Field, PayloadSchemaType Schema)> indexes, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        foreach (var (field, schema) in indexes)
            await MakeIndexAsync(field, schema, ct).ConfigureAwait(false);
        return this;
    }

    public async Task<CollectionInfo> DescribeAsync(CancellationToken ct)
    {
        var info = await _qdrant.GetCollectionInfoAsync(VectorStoreName, ct).ConfigureAwait(false);
        return new CollectionInfo
        {
            Name = VectorStoreName,
            Dimension = (int)Dimension,
            VectorsCount = (int)info.PointsCount,
            Status = info.Status.ToString(),
        };
    }

    public async Task<bool> BuildAsync(IEnumerable<(string Field, PayloadSchemaType Schema)>? indexes = null, CancellationToken cancellationToken = default)
    {
        var exists = await _qdrant.CollectionExistsAsync(VectorStoreName, cancellationToken).ConfigureAwait(false);

        if (!exists)
        {
            await CreateAsync(cancellationToken)
                .ConfigureAwait(false);
            _logger.LogInformation("Collection {Name} created.", VectorStoreName);
        }

        if (indexes is not null)
            await MakeIndexesAsync(indexes, cancellationToken).ConfigureAwait(false);

        return exists;
    }
}
