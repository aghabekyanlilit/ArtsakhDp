using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Queries;

public class GetUserConversationsQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
