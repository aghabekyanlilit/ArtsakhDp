namespace ArtsakhApp.Domain.Entities.Chatting;

public class NotificationReceiver : BaseEntity
{
    public string ReceiverId { set; get; }
    public User Receiver { set; get; }
    
    public ReceivingState State { get; set; }
    
    public List<MessageReceiver> Receivers { set; get; }
}
