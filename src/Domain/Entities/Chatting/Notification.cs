using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities.Chatting;

public class Notification : BaseNotification
{
    public List<NotificationReceiver> Receivers { set; get; }
}
