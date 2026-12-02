using CourierParcelTrackingSystem.API.Data;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CourierParcelTrackingSystem.API.Repositories.Implementations;

public class AiModelRepository : IAiModelRepository
{
    private readonly ApplicationDbContext _context;

    public AiModelRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AiModel?> GetActiveGroqModelAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.AiModels
            .Include(m => m.AiProvider)
            .AsNoTracking()
            .FirstOrDefaultAsync(m =>
                m.IsActive &&
                !m.IsDeleted &&
                m.AiProvider.ProviderCode == "GROQ" &&
                m.AiProvider.IsActive &&
                !m.AiProvider.IsDeleted,
                cancellationToken);
    }
}