using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class UpdateGroupConversationCommand
{
    public Guid ConversationId { get; set; }
    public string Name { get; set; } 
    public IFormFile? GroupPhoto { get; set; }
}
