using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Conversations.Models.Queries;

public class GetGroupConversationsQuery : PaginatedQuery
{
    public string? Search { get; set; }
}
