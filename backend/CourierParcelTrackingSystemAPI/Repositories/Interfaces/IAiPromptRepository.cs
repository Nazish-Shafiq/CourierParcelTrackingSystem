using CourierParcelTrackingSystem.API.Entities;

namespace CourierParcelTrackingSystem.API.Repositories.Interfaces;

public interface IAiPromptRepository
{
    Task<AiPrompt?> GetActivePromptAsync(
        string promptKey,
        CancellationToken cancellationToken = default);
}