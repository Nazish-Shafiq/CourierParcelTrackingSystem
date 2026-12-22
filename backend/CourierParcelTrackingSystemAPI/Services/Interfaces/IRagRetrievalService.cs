using CourierParcelTrackingSystem.API.DTOs.Knowledge;

namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface IRagRetrievalService
{
    Task<IReadOnlyList<KnowledgeSearchResultDto>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default);
}
