using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Queries;

public class GetMessagesQuery : PaginatedQuery
{
    public Guid? ConversationId { get; set; }
    public Language Language { get; set; }
    public string? Search { get; set; }
}
