using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class BlockUserCommand
{
    public string UserId { get; set; }
}
