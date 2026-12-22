using CourierParcelTrackingSystem.API.Data;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CourierParcelTrackingSystem.API.Repositories;

public class ChatConversationRepository : IChatConversationRepository
{
    private readonly ApplicationDbContext _context;

    public ChatConversationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<ChatConversation?> GetOwnedActiveConversationAsync(
        int conversationId,
        int userId,
        CancellationToken cancellationToken = default) =>
        _context.ChatConversations.FirstOrDefaultAsync(
            conversation =>
                conversation.ConversationId == conversationId &&
                conversation.UserId == userId &&
                conversation.IsActive &&
                !conversation.IsDeleted,
            cancellationToken);

    public async Task<IReadOnlyList<ChatConversation>> GetConversationsAsync(
        int userId,
        CancellationToken cancellationToken = default) =>
        await _context.ChatConversations
            .AsNoTracking()
            .Where(conversation =>
                conversation.UserId == userId &&
                conversation.IsActive &&
                !conversation.IsDeleted)
            .OrderByDescending(conversation =>
                conversation.LastMessageAt ?? conversation.CreatedAt)
            .ThenByDescending(conversation => conversation.ConversationId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ChatMessage>?> GetMessagesAsync(
        int conversationId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var isOwnedConversation = await _context.ChatConversations
            .AsNoTracking()
            .AnyAsync(conversation =>
                conversation.ConversationId == conversationId &&
                conversation.UserId == userId &&
                conversation.IsActive &&
                !conversation.IsDeleted,
                cancellationToken);

        if (!isOwnedConversation)
        {
            return null;
        }

        return await _context.ChatMessages
            .AsNoTracking()
            .Where(message =>
                message.ConversationId == conversationId &&
                message.Conversation.IsActive &&
                !message.Conversation.IsDeleted &&
                message.Conversation.UserId == userId)
            .OrderBy(message => message.CreatedAt)
            .ThenBy(message => message.MessageId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChatMessage>> GetRecentMessagesAsync(
        int conversationId,
        int count,
        CancellationToken cancellationToken = default)
    {
        var recentMessages = await _context.ChatMessages
            .AsNoTracking()
            .Where(message => message.ConversationId == conversationId)
            .OrderByDescending(message => message.CreatedAt)
            .ThenByDescending(message => message.MessageId)
            .Take(count)
            .ToListAsync(cancellationToken);

        recentMessages.Reverse();
        return recentMessages;
    }

    public async Task AddConversationAsync(
        ChatConversation conversation,
        CancellationToken cancellationToken = default)
    {
        await _context.ChatConversations.AddAsync(
            conversation,
            cancellationToken);
    }

    public async Task AddMessageAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default)
    {
        await _context.ChatMessages.AddAsync(message, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
