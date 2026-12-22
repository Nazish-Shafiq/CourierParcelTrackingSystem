using CourierParcelTrackingSystem.API.DTOs.Knowledge;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using CourierParcelTrackingSystem.API.Services.Interfaces;

namespace CourierParcelTrackingSystem.API.Services;

public sealed class RagRetrievalService : IRagRetrievalService
{
    private const int DefaultResultLimit = 5;
    private const float DefaultScoreThreshold = 0.55f;
    private const int MaximumResultLimit = 10;

    private readonly IGeminiEmbeddingService _embeddingService;
    private readonly IQdrantKnowledgeService _qdrantKnowledgeService;
    private readonly IKnowledgeDocumentRepository _knowledgeDocumentRepository;
    private readonly int _resultLimit;
    private readonly float _scoreThreshold;

    public RagRetrievalService(
        IGeminiEmbeddingService embeddingService,
        IQdrantKnowledgeService qdrantKnowledgeService,
        IKnowledgeDocumentRepository knowledgeDocumentRepository,
        IConfiguration configuration)
    {
        _embeddingService = embeddingService;
        _qdrantKnowledgeService = qdrantKnowledgeService;
        _knowledgeDocumentRepository = knowledgeDocumentRepository;

        _resultLimit = configuration.GetValue<int?>("Rag:ResultLimit")
            ?? DefaultResultLimit;
        if (_resultLimit is < 1 or > MaximumResultLimit)
        {
            throw new InvalidOperationException(
                $"RAG result limit must be between 1 and {MaximumResultLimit}.");
        }

        _scoreThreshold = configuration.GetValue<float?>("Rag:ScoreThreshold")
            ?? DefaultScoreThreshold;
        if (!float.IsFinite(_scoreThreshold) ||
            _scoreThreshold is < 0f or > 1f)
        {
            throw new InvalidOperationException(
                "RAG score threshold must be between 0 and 1.");
        }
    }

    public async Task<IReadOnlyList<KnowledgeSearchResultDto>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var queryEmbedding = await _embeddingService.GenerateQueryEmbeddingAsync(
            query,
            cancellationToken);
        var candidates = await _qdrantKnowledgeService.SearchRelevantChunksAsync(
            queryEmbedding,
            _resultLimit,
            _scoreThreshold,
            cancellationToken: cancellationToken);

        if (candidates.Count == 0)
        {
            return Array.Empty<KnowledgeSearchResultDto>();
        }

        var activeDocuments = await _knowledgeDocumentRepository
            .GetActiveByIdsAsync(
                candidates.Select(result => result.DocumentId).Distinct().ToArray(),
                cancellationToken);
        var documentsById = activeDocuments.ToDictionary(
            document => document.DocumentId);

        return candidates
            .Where(result => documentsById.ContainsKey(result.DocumentId))
            .Select(result =>
            {
                var document = documentsById[result.DocumentId];
                return new KnowledgeSearchResultDto(
                    document.DocumentId,
                    document.Title,
                    document.OriginalFileName,
                    result.ChunkIndex,
                    result.ChunkText,
                    result.SimilarityScore);
            })
            .ToList();
    }
}
