using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Domain._Common;

public class BaseNotification(string title, string senderId, string? body = null) : BaseEntity
{
    public string Title { set; get; } = title;
    public string? Body { set; get; } = body;

    public string SenderId { set; get; } = senderId;
    public User Sender { set; get; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
}
