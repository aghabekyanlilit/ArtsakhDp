using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ActionHistories.Models.Queries;
public class GetActionHistoriesQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public EntityType? EntityType { get; set; }
    public HistoryEventType? EventType { get; set;}
}
