namespace ArtsakhApp.Domain.Entities.Chatting;

[IgnoreAudit]
public class ChatMessage : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; }

    public string SenderId { get; set; }
    public User Sender { get; set; }

    public string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
