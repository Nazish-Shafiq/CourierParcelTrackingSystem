namespace CourierParcelTrackingSystem.API.Entities;

public partial class User
{
    public virtual ICollection<ChatConversation> ChatConversations { get; set; } =
        new List<ChatConversation>();
}
