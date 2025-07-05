namespace ArtsakhApp.Domain.Entities.Chatting;

public class MessageReceiver : BaseEntity
{
    public string SenderId { set; get; }
    public User Sender { set; get; }
    public ReceivingState State { get; set; }
    
    public List<MessageReceiver> Receivers { set; get; }
}
