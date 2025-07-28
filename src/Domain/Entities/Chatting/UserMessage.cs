namespace ArtsakhApp.Domain.Entities.Chatting;

public class UserMessage : BaseEntity
{
    public string UserId { set; get; }
    public User User { set; get; }
    public SendingState State { get; set; }
    
    public Message Message { get; set; }
    public Guid MessageId { get; set; }
}
