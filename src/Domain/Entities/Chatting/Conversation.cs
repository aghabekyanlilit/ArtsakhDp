namespace ArtsakhApp.Domain.Entities.Chatting;

public class Conversation : BaseEntity
{
    public ConversationType Type { get; set; } 
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ConversationParticipant> Participants { get; set; }
    public ICollection<ChatMessage> Messages { get; set; }
}
