using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class CreateGroupConversationCommand
{
    public string Name { get; set; } 
    public IFormFile? GroupPhoto { get; set; }
    public List<string> ParticipantUserIds { get; set; }
}
