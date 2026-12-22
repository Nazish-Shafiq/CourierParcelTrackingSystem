using CourierParcelTrackingSystem.API.DTOs.Knowledge;

namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface IKnowledgeDocumentService
{
    Task<KnowledgeDocumentResponseDto> UploadDocumentAsync(
        KnowledgeDocumentUploadRequestDto request,
        int uploadedByUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeDocumentResponseDto>> GetAllDocumentsAsync(
        CancellationToken cancellationToken = default);

    Task<KnowledgeDocumentResponseDto?> GetDocumentByIdAsync(
        int documentId,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteDocumentAsync(
        int documentId,
        CancellationToken cancellationToken = default);
}
