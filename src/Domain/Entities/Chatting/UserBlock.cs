using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities.Chatting;

public class UserBlock : BaseEntity
{
    public string BlockerId { get; set; }
    public User Blocker { get; set; }

    public string BlockedId { get; set; }
    public User Blocked { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
