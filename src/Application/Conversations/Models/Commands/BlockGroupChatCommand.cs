namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class BlockGroupChatCommand
{
    public Guid ConversationId { get; set; }
}

public class UnblockGroupChatCommand
{
    public Guid ConversationId { get; set; }
}
