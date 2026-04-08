using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Queries;

public class GetGroupConversationsQuery : PaginatedQuery
{
    public string? Search { get; set; }
    public Language? Language { get; set; }
}
