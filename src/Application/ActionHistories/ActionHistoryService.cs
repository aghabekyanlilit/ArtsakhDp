using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ActionHistories;
public class ActionHistoryService(
    IApplicationDbContext context, 
    ICurrentUserService currentUserService) : IActionHistoryService
{
    public async Task CreateAsync(
       Guid entityId,
       EntityType entityType,
       HistoryEventType eventType,
       string? comment = null,
       string? targetDisplayName = null,
       CancellationToken cancellationToken = default)
    {
        var roles = currentUserService.GetUserRoles().ToList();
        var performedByRole = roles.FirstOrDefault() ?? "Unknown";

        var actionHistory = new ActionHistory
        {
            EntityId = entityId,
            EntityType = entityType,
            EventType = eventType,
            PerformedByUserId = currentUserService.Id!,
            PerformedByRole = performedByRole,
            Comment = comment,
            TargetDisplayName = targetDisplayName,
            PerformedAt = DateTime.UtcNow
        };

        await context.ActionHistories.AddAsync(actionHistory, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
