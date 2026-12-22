namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

/// <summary>Chatbot reply and conversation information returned to the caller.</summary>
public class ChatbotResponseDto
{
    // AI-generated response.
    public string Reply { get; set; } = string.Empty;

    // Indicates whether the request was successful.
    public bool Success { get; set; }

    // Optional error message.
    public string? ErrorMessage { get; set; }

    public string? ErrorCode { get; set; }

    public int? ConversationId { get; set; }
}