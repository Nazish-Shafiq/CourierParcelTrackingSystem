using System.Security.Cryptography;
using System.Text;
using CourierParcelTrackingSystem.API.DTOs.Knowledge;
using CourierParcelTrackingSystem.API.Services.Interfaces;
using Grpc.Core;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace CourierParcelTrackingSystem.API.Services;

public sealed class QdrantKnowledgeService : IQdrantKnowledgeService
{
    private const int RequiredVectorSize = 768;
    private readonly QdrantClient _qdrantClient;
    private readonly ILogger<QdrantKnowledgeService> _logger;
    private readonly string _collectionName;

    public QdrantKnowledgeService(
        QdrantClient qdrantClient,
        IConfiguration configuration,
        ILogger<QdrantKnowledgeService> logger)
    {
        _qdrantClient = qdrantClient;
        _logger = logger;
        _collectionName = configuration["Qdrant:CollectionName"]?.Trim()
            ?? throw new InvalidOperationException(
                "Qdrant collection name is not configured.");

        if (string.IsNullOrWhiteSpace(_collectionName))
        {
            throw new InvalidOperationException(
                "Qdrant collection name is not configured.");
        }
    }

    public Task EnsureCollectionExistsAsync(
        CancellationToken cancellationToken = default)
    {
        return ExecuteQdrantOperationAsync(async () =>
        {
            if (!await _qdrantClient.CollectionExistsAsync(
                    _collectionName, cancellationToken))
            {
                try
                {
                    await _qdrantClient.CreateCollectionAsync(
                        _collectionName,
                        new VectorParams
                        {
                            Size = RequiredVectorSize,
                            Distance = Distance.Cosine
                        },
                        cancellationToken: cancellationToken);
                }
                catch (RpcException exception)
                    when (exception.StatusCode == StatusCode.AlreadyExists)
                {
                    // Another instance created the collection after our existence check.
                }
            }

            var collectionInfo = await _qdrantClient.GetCollectionInfoAsync(
                _collectionName, cancellationToken);
            var vectorConfig = collectionInfo.Config.Params.VectorsConfig;

            if (vectorConfig.ConfigCase != VectorsConfig.ConfigOneofCase.Params ||
                vectorConfig.Params.Size != RequiredVectorSize ||
                vectorConfig.Params.Distance != Distance.Cosine)
            {
                throw new InvalidOperationException(
                    $"Qdrant collection '{_collectionName}' must use one " +
                    $"{RequiredVectorSize}-dimensional cosine vector.");
            }
        }, "ensure the knowledge collection", cancellationToken);
    }

    public async Task StoreDocumentChunksAsync(
        int documentId,
        string documentTitle,
        string originalFileName,
        IReadOnlyList<TextChunkDto> chunks,
        IReadOnlyList<float[]> embeddings,
        CancellationToken cancellationToken = default)
    {
        ValidateDocumentId(documentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFileName);
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(embeddings);

        if (chunks.Count != embeddings.Count)
        {
            throw new ArgumentException(
                "Each document chunk must have exactly one embedding.",
                nameof(embeddings));
        }

        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];
            if (chunk is null ||
                chunk.ChunkIndex != index ||
                string.IsNullOrWhiteSpace(chunk.Text))
            {
                throw new ArgumentException(
                    "Chunks must contain non-empty text and sequential zero-based indexes.",
                    nameof(chunks));
            }

            ValidateVector(embeddings[index], nameof(embeddings));
        }

        await EnsureCollectionExistsAsync(cancellationToken);

        if (chunks.Count == 0)
        {
            await DeleteDocumentVectorsAsync(documentId, cancellationToken);
            return;
        }

        await ExecuteQdrantOperationAsync(async () =>
        {
            var points = new List<PointStruct>(chunks.Count);
            for (var index = 0; index < chunks.Count; index++)
            {
                var chunk = chunks[index];
                points.Add(new PointStruct
                {
                    Id = CreatePointId(documentId, chunk.ChunkIndex),
                    Vectors = embeddings[index],
                    Payload =
                    {
                        ["DocumentId"] = (long)documentId,
                        ["DocumentTitle"] = documentTitle,
                        ["OriginalFileName"] = originalFileName,
                        ["ChunkIndex"] = (long)chunk.ChunkIndex,
                        ["ChunkText"] = chunk.Text
                    }
                });
            }

            await _qdrantClient.UpsertAsync(
                _collectionName,
                points,
                cancellationToken: cancellationToken);

            var stalePointsFilter = new Filter
            {
                Must =
                {
                    Conditions.Match("DocumentId", (long)documentId),
                    Conditions.Range(
                        "ChunkIndex",
                        new Qdrant.Client.Grpc.Range
                        {
                            Gte = (double)chunks.Count
                        })
                }
            };

            await _qdrantClient.DeleteAsync(
                _collectionName,
                stalePointsFilter,
                cancellationToken: cancellationToken);
        }, "store document chunks", cancellationToken);
    }

    public async Task<IReadOnlyList<KnowledgeSearchResultDto>> SearchRelevantChunksAsync(
        IReadOnlyList<float> queryEmbedding,
        int limit,
        float? scoreThreshold = null,
        Filter? additionalFilter = null,
        CancellationToken cancellationToken = default)
    {
        ValidateVector(queryEmbedding, nameof(queryEmbedding));
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(limit), "Result limit must be greater than zero.");
        }

        if (scoreThreshold.HasValue &&
            (!float.IsFinite(scoreThreshold.Value) ||
             scoreThreshold.Value < -1f ||
             scoreThreshold.Value > 1f))
        {
            throw new ArgumentOutOfRangeException(
                nameof(scoreThreshold),
                "Similarity score threshold must be between -1 and 1.");
        }

        await EnsureCollectionExistsAsync(cancellationToken);

        return await ExecuteQdrantOperationAsync(async () =>
        {
            var points = await _qdrantClient.QueryAsync(
                _collectionName,
                queryEmbedding.ToArray(),
                filter: additionalFilter,
                limit: (ulong)limit,
                payloadSelector: true,
                scoreThreshold: scoreThreshold,
                cancellationToken: cancellationToken);

            var results = new List<KnowledgeSearchResultDto>(points.Count);
            foreach (var point in points)
            {
                if (!point.Payload.TryGetValue("DocumentId", out var documentIdValue) ||
                    !documentIdValue.HasIntegerValue ||
                    documentIdValue.IntegerValue <= 0 ||
                    documentIdValue.IntegerValue > int.MaxValue ||
                    !point.Payload.TryGetValue("DocumentTitle", out var titleValue) ||
                    !titleValue.HasStringValue ||
                    string.IsNullOrWhiteSpace(titleValue.StringValue) ||
                    !point.Payload.TryGetValue("OriginalFileName", out var fileNameValue) ||
                    !fileNameValue.HasStringValue ||
                    string.IsNullOrWhiteSpace(fileNameValue.StringValue) ||
                    !point.Payload.TryGetValue("ChunkIndex", out var chunkIndexValue) ||
                    !chunkIndexValue.HasIntegerValue ||
                    chunkIndexValue.IntegerValue < 0 ||
                    chunkIndexValue.IntegerValue > int.MaxValue ||
                    !point.Payload.TryGetValue("ChunkText", out var chunkTextValue) ||
                    !chunkTextValue.HasStringValue ||
                    string.IsNullOrWhiteSpace(chunkTextValue.StringValue) ||
                    !float.IsFinite(point.Score))
                {
                    continue;
                }

                results.Add(new KnowledgeSearchResultDto(
                    (int)documentIdValue.IntegerValue,
                    titleValue.StringValue,
                    fileNameValue.StringValue,
                    (int)chunkIndexValue.IntegerValue,
                    chunkTextValue.StringValue,
                    point.Score));
            }

            return results;
        }, "search document chunks", cancellationToken);
    }

    public async Task DeleteDocumentVectorsAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        ValidateDocumentId(documentId);

        await ExecuteQdrantOperationAsync(async () =>
        {
            if (!await _qdrantClient.CollectionExistsAsync(
                    _collectionName, cancellationToken))
            {
                return;
            }

            await _qdrantClient.DeleteAsync(
                _collectionName,
                Conditions.Match("DocumentId", (long)documentId),
                cancellationToken: cancellationToken);
        }, "delete document vectors", cancellationToken);
    }

    private async Task ExecuteQdrantOperationAsync(
        Func<Task> operation,
        string operationName,
        CancellationToken cancellationToken)
    {
        try
        {
            await operation();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (RpcException exception)
        {
            _logger.LogError(
                exception,
                "Qdrant failed to {OperationName}.",
                operationName);
            throw new InvalidOperationException(
                "The knowledge vector database operation failed.");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Qdrant failed to {OperationName}.",
                operationName);
            throw new InvalidOperationException(
                "The knowledge vector database operation failed.");
        }
    }

    private async Task<T> ExecuteQdrantOperationAsync<T>(
        Func<Task<T>> operation,
        string operationName,
        CancellationToken cancellationToken)
    {
        try
        {
            return await operation();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (RpcException exception)
        {
            _logger.LogError(
                exception,
                "Qdrant failed to {OperationName}.",
                operationName);
            throw new InvalidOperationException(
                "The knowledge vector database operation failed.");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Qdrant failed to {OperationName}.",
                operationName);
            throw new InvalidOperationException(
                "The knowledge vector database operation failed.");
        }
    }

    private static void ValidateDocumentId(int documentId)
    {
        if (documentId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(documentId), "Document ID must be greater than zero.");
        }
    }

    private static void ValidateVector(
        IReadOnlyList<float>? vector,
        string parameterName)
    {
        ArgumentNullException.ThrowIfNull(vector, parameterName);

        if (vector.Count != RequiredVectorSize ||
            vector.Any(value => !float.IsFinite(value)))
        {
            throw new ArgumentException(
                $"Embedding must contain exactly {RequiredVectorSize} finite values.",
                parameterName);
        }
    }

    private static Guid CreatePointId(int documentId, int chunkIndex)
    {
        var key = Encoding.UTF8.GetBytes($"{documentId}:{chunkIndex}");
        var hash = SHA256.HashData(key);
        return new Guid(hash.AsSpan(0, 16));
    }
}
