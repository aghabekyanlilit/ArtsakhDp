namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class AddGroupParticipantsCommand
{
    public Guid ConversationId { get; set; }
    public List<string> UserIds { get; set; }
}
