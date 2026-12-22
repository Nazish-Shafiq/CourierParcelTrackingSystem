namespace CourierParcelTrackingSystem.API.Entities;

public partial class ChatConversation
{
    public int ConversationId { get; set; }

    public int UserId { get; set; }

    public string? Title { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? LastMessageAt { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public virtual ICollection<ChatMessage> ChatMessages { get; set; } =
        new List<ChatMessage>();

    public virtual User User { get; set; } = null!;
}
