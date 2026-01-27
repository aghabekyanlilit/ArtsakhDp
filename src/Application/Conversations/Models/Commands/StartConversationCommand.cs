using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class StartConversationCommand
{
    public string InitiatorId { get; set; }
    public string TargetId { get; set; }
    public ConversationType ConversationType { get; set; }
}
