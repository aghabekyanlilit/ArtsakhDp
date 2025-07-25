namespace ArtsakhApp.Domain.Entities.Chatting;

public class UserNotification : BaseEntity
{
    public string UserId { set; get; }
    public User User { set; get; }
    public SendingState State { get; set; }
    
    public Notification Notification { get; set; }
    public Guid NotificationId { get; set; }

    public UserNotification(string userId, Guid notificationId) 
    {
        UserId = userId;
        NotificationId = notificationId;
        State = SendingState.Pending;
    }
}
