using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class GetOrCreateConversationCommand
{
    public string InitiatorId { get; set; } 
    public string? TargetUserId { get; set; }   // null for support
    //public ConversationType Type { get; set; }  // Direct | Support
}
