using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Queries;

public class GetSupportMessagesQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
