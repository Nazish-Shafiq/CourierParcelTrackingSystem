using CourierParcelTrackingSystem.API.DTOs.Chatbot;

namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface IChatbotService
{
    Task<ChatbotResponseDto> SendMessageAsync(
        int userId,
        string message,
        CancellationToken cancellationToken = default);
}