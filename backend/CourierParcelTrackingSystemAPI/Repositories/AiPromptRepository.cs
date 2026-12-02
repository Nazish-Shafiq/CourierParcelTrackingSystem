using CourierParcelTrackingSystem.API.Data;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CourierParcelTrackingSystem.API.Repositories;

public class AiPromptRepository : IAiPromptRepository
{
    private readonly ApplicationDbContext _context;

    public AiPromptRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AiPrompt?> GetActivePromptAsync(
        string promptKey,
        CancellationToken cancellationToken = default)
    {
        return await _context.AiPrompts
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.PromptKey == promptKey
                     && p.IsActive
                     && !p.IsDeleted
                     && p.PromptText != null
                     && p.PromptText != "",
                cancellationToken);
    }
}