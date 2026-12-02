using CourierParcelTrackingSystem.API.Data;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;

namespace CourierParcelTrackingSystem.API.Repositories;

public class AiRequestRepository : IAiRequestRepository
{
    private readonly ApplicationDbContext _context;

    public AiRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        AiRequest request,
        CancellationToken cancellationToken = default)
    {
        await _context.AiRequests.AddAsync(
            request,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}