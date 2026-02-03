using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Queries;

public class GetConversationQuery
{
    public string Search { get; set; }
    public Language Language { get; set; }
}
