namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class AddMessageCommand
{
    public Guid ConversationId { get; set; }
    public string SenderId { get; set; }
    public string Body { get; set; }
}
