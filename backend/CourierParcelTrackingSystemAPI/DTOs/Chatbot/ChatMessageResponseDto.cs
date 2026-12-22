namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

/// <summary>A user or assistant message in a conversation.</summary>
public sealed record ChatMessageResponseDto(
    int MessageId,
    string Role,
    string Content,
    DateTimeOffset CreatedAt);
