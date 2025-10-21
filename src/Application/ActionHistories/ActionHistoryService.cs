using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories.Models.Queries;
using ArtsakhApp.Application.ActionHistories.Models.Responses;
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
        var performedByRole = roles.FirstOrDefault();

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

    public async Task<PaginatedList<ActionHistoryResponse>> GetPaginatedAsync(
        GetActionHistoriesQuery query,
        CancellationToken cancellationToken)
    {
        var actionHistories = context.ActionHistories.AsNoTracking().AsQueryable();

        if (query.EntityType.HasValue)
            actionHistories = actionHistories.Where(a => a.EntityType == query.EntityType.Value);

        if (query.EventType.HasValue)
            actionHistories = actionHistories.Where(a => a.EventType == query.EventType.Value);

        return await actionHistories
            .OrderByDescending(a => a.PerformedAt)
            .Select(a => new ActionHistoryResponse
            {
                Id = a.Id,
                EntityId = a.EntityId,
                EntityType = a.EntityType,
                EventType = a.EventType,
                TargetDisplayName = a.TargetDisplayName,
                Comment = a.Comment,
                PerformedByUserId = a.PerformedByUserId,
                PerformedByRole = a.PerformedByRole,
                PerformedAt = a.PerformedAt
            })
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }
}
