namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

/// <summary>Summary of a conversation belonging to the authenticated user.</summary>
public sealed record ChatConversationResponseDto(
    int ConversationId,
    string? Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? LastMessageAt);
