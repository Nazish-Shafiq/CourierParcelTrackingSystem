using CourierParcelTrackingSystem.API.Entities;

namespace CourierParcelTrackingSystem.API.Repositories.Interfaces;

public interface IAiModelRepository
{
    Task<AiModel?> GetActiveGroqModelAsync(
        CancellationToken cancellationToken = default);
}