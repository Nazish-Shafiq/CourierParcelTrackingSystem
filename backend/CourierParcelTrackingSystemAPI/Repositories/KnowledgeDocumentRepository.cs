using CourierParcelTrackingSystem.API.Data;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CourierParcelTrackingSystem.API.Repositories;

public class KnowledgeDocumentRepository : IKnowledgeDocumentRepository
{
    private readonly ApplicationDbContext _context;

    public KnowledgeDocumentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<KnowledgeDocument> AddAsync(
        KnowledgeDocument document,
        CancellationToken cancellationToken = default)
    {
        await _context.KnowledgeDocuments.AddAsync(
            document,
            cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return document;
    }

    public Task<KnowledgeDocument?> GetByIdAsync(
        int documentId,
        CancellationToken cancellationToken = default) =>
        _context.KnowledgeDocuments
            .AsNoTracking()
            .Where(document =>
                document.DocumentId == documentId &&
                document.IsActive &&
                !document.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<KnowledgeDocument?> GetByIdForDeletionAsync(
        int documentId,
        CancellationToken cancellationToken = default) =>
        _context.KnowledgeDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                document => document.DocumentId == documentId,
                cancellationToken);

    public async Task<IReadOnlyList<KnowledgeDocument>> GetActiveByIdsAsync(
        IReadOnlyCollection<int> documentIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentIds);

        var ids = documentIds
            .Where(documentId => documentId > 0)
            .Distinct()
            .ToArray();
        if (ids.Length == 0)
        {
            return Array.Empty<KnowledgeDocument>();
        }

        return await _context.KnowledgeDocuments
            .AsNoTracking()
            .Where(document =>
                ids.Contains(document.DocumentId) &&
                document.IsActive &&
                !document.IsDeleted)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<KnowledgeDocument>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await _context.KnowledgeDocuments
            .AsNoTracking()
            .Where(document =>
                document.IsActive &&
                !document.IsDeleted)
            .OrderByDescending(document => document.CreatedAt)
            .ThenByDescending(document => document.DocumentId)
            .ToListAsync(cancellationToken);

    public async Task UpdateAsync(
        KnowledgeDocument document,
        CancellationToken cancellationToken = default)
    {
        _context.KnowledgeDocuments.Update(document);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> SoftDeleteAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _context.KnowledgeDocuments
            .FirstOrDefaultAsync(candidate =>
                candidate.DocumentId == documentId &&
                !candidate.IsDeleted,
                cancellationToken);

        if (document == null)
        {
            return false;
        }

        document.IsActive = false;
        document.IsDeleted = true;
        document.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
