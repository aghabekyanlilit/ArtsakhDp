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
}
