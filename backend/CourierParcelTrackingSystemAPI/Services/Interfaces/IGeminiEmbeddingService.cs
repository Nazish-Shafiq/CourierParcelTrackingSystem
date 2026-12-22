
namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface IGeminiEmbeddingService
{
    // Generate an embedding for a document chunk.
    Task<float[]> GenerateDocumentEmbeddingAsync(
        string title,
        string text,
        CancellationToken cancellationToken = default);

    // Generate an embedding for a user's search question.
    Task<float[]> GenerateQueryEmbeddingAsync(
        string query,
        CancellationToken cancellationToken = default);
}
