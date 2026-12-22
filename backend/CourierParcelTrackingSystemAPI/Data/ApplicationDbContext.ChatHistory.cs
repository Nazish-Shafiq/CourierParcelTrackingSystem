using CourierParcelTrackingSystem.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace CourierParcelTrackingSystem.API.Data;

public partial class ApplicationDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChatConversation>(entity =>
        {
            entity.ToTable("ChatConversations");
            entity.HasKey(conversation => conversation.ConversationId);

            entity.HasIndex(
                    conversation => new
                    {
                        conversation.UserId,
                        conversation.IsDeleted,
                        conversation.IsActive,
                        conversation.LastMessageAt,
                        conversation.CreatedAt
                    },
                    "IX_ChatConversations_User_Status_LastMessage")
                .IsDescending(false, false, false, true, true)
                .IncludeProperties(conversation => conversation.Title);

            entity.Property(conversation => conversation.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(conversation => conversation.IsActive)
                .HasDefaultValue(true);
            entity.Property(conversation => conversation.IsDeleted)
                .HasDefaultValue(false);
            entity.Property(conversation => conversation.LastMessageAt)
                .HasPrecision(0);
            entity.Property(conversation => conversation.Title)
                .HasMaxLength(200);
            entity.Property(conversation => conversation.UpdatedAt)
                .HasPrecision(0);

            entity.HasOne(conversation => conversation.User)
                .WithMany(user => user.ChatConversations)
                .HasForeignKey(conversation => conversation.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChatConversations_Users");
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.ToTable(
                "ChatMessages",
                table => table.HasCheckConstraint(
                    "CK_ChatMessages_Role",
                    "[Role] IN (N'user', N'assistant')"));
            entity.HasKey(message => message.MessageId);

            entity.HasIndex(
                    message => new
                    {
                        message.ConversationId,
                        message.CreatedAt,
                        message.MessageId
                    },
                    "IX_ChatMessages_Conversation_Created")
                .IsDescending(false, true, true);

            entity.Property(message => message.Content)
                .HasColumnType("nvarchar(max)");
            entity.Property(message => message.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(message => message.Role)
                .HasMaxLength(20);

            entity.HasOne(message => message.Conversation)
                .WithMany(conversation => conversation.ChatMessages)
                .HasForeignKey(message => message.ConversationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChatMessages_ChatConversations");
        });
    }
}
