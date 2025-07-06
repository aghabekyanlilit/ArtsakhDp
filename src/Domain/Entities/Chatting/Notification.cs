using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities.Chatting;

public class Notification : BaseNotification
{
    public ICollection<UserNotification> UserNotifications { set; get; }
}
