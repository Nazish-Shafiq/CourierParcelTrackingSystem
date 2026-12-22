namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

/// <summary>Message and optional conversation identifier sent to the chatbot.</summary>
public class ChatbotRequestDto
{
    // Message entered by the user.
    public string Message { get; set; } = string.Empty;

    // Omit to start a new conversation.
    public int? ConversationId { get; set; }
}