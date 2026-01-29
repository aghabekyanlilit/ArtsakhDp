namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class SendMessageCommand
{
    public Guid? ConversationId { get; set; } 
    public string? RecipientId { get; set; } 
    public string Body { get; set; } = default!;
}
