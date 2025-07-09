namespace ArtsakhApp.Domain.Entities.Chatting;

public class Message : BaseEntity
{
    public string Body { set; get; }
    public string SenderId { set; get; }
    public User Sender { set; get; }
    public DateTime Created { get; set; }
    public ICollection<UserMessage> UserMessages { set; get; }
}
