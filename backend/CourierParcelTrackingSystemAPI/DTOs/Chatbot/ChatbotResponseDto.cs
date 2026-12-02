namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

public class ChatbotResponseDto
{
    // AI-generated response.
    public string Reply { get; set; } = string.Empty;

    // Indicates whether the request was successful.
    public bool Success { get; set; }

    // Optional error message.
    public string? ErrorMessage { get; set; }
}