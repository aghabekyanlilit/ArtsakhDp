using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Conversations.Models.Queries;

public class GetMessagesQuery : PaginatedQuery
{
    public Guid ConversationId { get; set; }
    public string UserId { get; set; }
}
