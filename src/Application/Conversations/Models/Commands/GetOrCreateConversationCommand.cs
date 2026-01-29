using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class GetOrCreateConversationCommand
{
    public string? TargetUserId { get; set; }   // null for support
    //public ConversationType Type { get; set; }  // Direct | Support
}
