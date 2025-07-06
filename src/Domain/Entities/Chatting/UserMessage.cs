namespace ArtsakhApp.Domain.Entities.Chatting;

public class UserMessage : BaseEntity
{
    public string ReceiverId { set; get; }
    public User Receiver { set; get; }
    public ReceivingState State { get; set; }
    
    public Message Message { get; set; }
    public Guid MessageId { get; set; }
}
