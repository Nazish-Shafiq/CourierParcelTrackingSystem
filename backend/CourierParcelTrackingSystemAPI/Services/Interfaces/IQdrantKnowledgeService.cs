using CourierParcelTrackingSystem.API.DTOs.Knowledge;
using Qdrant.Client.Grpc;

namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface IQdrantKnowledgeService
{
    Task EnsureCollectionExistsAsync(
        CancellationToken cancellationToken = default);

    Task StoreDocumentChunksAsync(
        int documentId,
        string documentTitle,
        string originalFileName,
        IReadOnlyList<TextChunkDto> chunks,
        IReadOnlyList<float[]> embeddings,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeSearchResultDto>> SearchRelevantChunksAsync(
        IReadOnlyList<float> queryEmbedding,
        int limit,
        float? scoreThreshold = null,
        Filter? additionalFilter = null,
        CancellationToken cancellationToken = default);

    Task DeleteDocumentVectorsAsync(
        int documentId,
        CancellationToken cancellationToken = default);
}
