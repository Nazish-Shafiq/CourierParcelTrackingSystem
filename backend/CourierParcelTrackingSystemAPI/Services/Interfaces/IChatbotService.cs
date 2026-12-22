using System.Security.Claims;
using CourierParcelTrackingSystem.API.DTOs.Chatbot;

namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface IChatbotService
{
    Task<ChatbotResponseDto> SendMessageAsync(
        int userId,
        string message,
        CancellationToken cancellationToken = default);

    Task<ChatbotResponseDto> SendMessageAsync(
        int userId,
        string message,
        int? conversationId,
        CancellationToken cancellationToken = default);

    Task<ChatbotResponseDto> SendMessageAsync(
        int userId,
        string message,
        int? conversationId,
        ClaimsPrincipal caller,
        CancellationToken cancellationToken = default);

    Task<ParcelFunctionToolExecutionResultDto> ExecuteParcelToolAsync(
        ClaimsPrincipal caller,
        string? functionName,
        string? argumentsJson,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatConversationResponseDto>> GetConversationsAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatMessageResponseDto>?> GetConversationMessagesAsync(
        int userId,
        int conversationId,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteConversationAsync(
        int userId,
        int conversationId,
        CancellationToken cancellationToken = default);
}