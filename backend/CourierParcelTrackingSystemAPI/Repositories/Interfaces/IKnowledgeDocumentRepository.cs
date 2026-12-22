using CourierParcelTrackingSystem.API.Entities;

namespace CourierParcelTrackingSystem.API.Repositories.Interfaces;

public interface IKnowledgeDocumentRepository
{
    Task<KnowledgeDocument> AddAsync(
        KnowledgeDocument document,
        CancellationToken cancellationToken = default);

    Task<KnowledgeDocument?> GetByIdAsync(
        int documentId,
        CancellationToken cancellationToken = default);

    Task<KnowledgeDocument?> GetByIdForDeletionAsync(
        int documentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeDocument>> GetActiveByIdsAsync(
        IReadOnlyCollection<int> documentIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeDocument>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        KnowledgeDocument document,
        CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(
        int documentId,
        CancellationToken cancellationToken = default);
}
