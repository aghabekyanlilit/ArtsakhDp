namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class RemoveGroupParticipantCommand
{
    public Guid ConversationId { get; set; }
    public string UserId { get; set; }
}
