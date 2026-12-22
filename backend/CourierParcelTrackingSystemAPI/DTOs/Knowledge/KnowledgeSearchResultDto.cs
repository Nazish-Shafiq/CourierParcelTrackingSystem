namespace CourierParcelTrackingSystem.API.DTOs.Knowledge;

/// <summary>Represents a relevant text chunk retrieved from the knowledge collection.</summary>
public sealed record KnowledgeSearchResultDto(
    int DocumentId,
    string DocumentTitle,
    string OriginalFileName,
    int ChunkIndex,
    string ChunkText,
    float SimilarityScore);
