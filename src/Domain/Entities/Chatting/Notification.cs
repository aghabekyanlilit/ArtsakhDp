using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities.Chatting;

public class Notification(string title, string? body = null) : BaseNotification(title, body)
{
    public Guid? NotificationUserFilterId { get; set; }
    public NotificationUserFilter? NotificationUserFilter { get; set; }
    public ICollection<UserNotification> UserNotifications { set; get; } = new List<UserNotification>();
}
