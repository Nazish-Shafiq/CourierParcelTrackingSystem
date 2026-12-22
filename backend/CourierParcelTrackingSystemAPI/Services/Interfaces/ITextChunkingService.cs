using CourierParcelTrackingSystem.API.DTOs.Knowledge;

namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface ITextChunkingService
{
    IReadOnlyList<TextChunkDto> Chunk(
        string text);
}
