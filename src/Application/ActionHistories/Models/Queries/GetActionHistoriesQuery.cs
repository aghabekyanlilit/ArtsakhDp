using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ActionHistories.Models.Queries;
public class GetActionHistoriesQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public EntityType? EntityType { get; set; }
    public HistoryEventType? EventType { get; set; }
    public string? TargetDisplayName { get; set; }
    public string? UserFirstName { get; set; }
    public string? UserLastName { get; set; }
    public string? UserEmail { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
}
