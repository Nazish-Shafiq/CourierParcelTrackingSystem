using CourierParcelTrackingSystem.API.Entities;

namespace CourierParcelTrackingSystem.API.Repositories.Interfaces;

public interface IChatConversationRepository
{
    Task<ChatConversation?> GetOwnedActiveConversationAsync(
        int conversationId,
        int userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatConversation>> GetConversationsAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatMessage>?> GetMessagesAsync(
        int conversationId,
        int userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatMessage>> GetRecentMessagesAsync(
        int conversationId,
        int count,
        CancellationToken cancellationToken = default);

    Task AddConversationAsync(
        ChatConversation conversation,
        CancellationToken cancellationToken = default);

    Task AddMessageAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
