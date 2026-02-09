namespace ArtsakhApp.Application.Conversations.Models.Responses;

public class ChatMessageResponse
{
    public Guid Id { get; set; }
    public string SenderId { get; set; }
    public string? SenderName { get; set; }
    public string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid ConversationId { get; set; }
    public ChatUserRole SenderRole { get; set; }
}

public enum ChatUserRole
{
    Customer = 0,
    Employee = 1
}
