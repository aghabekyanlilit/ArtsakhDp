using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories.Models.Queries;
using ArtsakhApp.Application.ActionHistories.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ActionHistories;
public interface IActionHistoryService
{
    Task CreateAsync(
        Guid entityId,
        EntityType entityType,
        HistoryEventType eventType,
        string? comment = null,
        string? targetDisplayName = null,
        CancellationToken cancellationToken = default);

    Task<PaginatedList<ActionHistoryResponse>> GetPaginatedAsync(
        GetActionHistoriesQuery query, 
        CancellationToken cancellationToken);
}
