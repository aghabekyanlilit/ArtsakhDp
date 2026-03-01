using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities.Chatting;

[IgnoreAudit]
public class Conversation : BaseAuditableEntity
{
    public ConversationType Type { get; set; }
    // Only populated for ConversationType.Group
    public string? Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Guid? GroupPhotoId { get; set; }
    public FileMetadata? GroupPhoto { get; set; }

    public ICollection<ConversationParticipant> Participants { get; set; }
    public ICollection<ChatMessage> Messages { get; set; }
}
