namespace ArtsakhApp.Domain.Entities.Chatting;

[IgnoreAudit]
public class ConversationParticipant : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; }

    public string UserId { get; set; }
    public User User { get; set; }

    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastReadAt { get; set; }
    public DateTimeOffset? LeftAt { get; set; }
}
