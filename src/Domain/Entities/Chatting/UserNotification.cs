namespace ArtsakhApp.Domain.Entities.Chatting;

public class UserNotification : BaseEntity
{
    public string ReceiverId { set; get; }
    public User Receiver { set; get; }
    public ReceivingState State { get; set; }
    
    public Notification Notification { get; set; }
    public Guid NotificationId { get; set; }
}
