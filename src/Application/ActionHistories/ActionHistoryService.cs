using System;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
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
        var langCode = LanguageHelper.ToCode(query.Language);

        var actionHistories =
             from history in context.ActionHistories
             join user in context.Users on history.PerformedByUserId equals user.Id
             join notification in context.Notifications
                on history.EntityId equals notification.Id into notificationJoin
             from notification in notificationJoin.DefaultIfEmpty()
             orderby history.PerformedAt descending
             select new
             {
                 history.Id,
                 history.EntityId,
                 history.EntityType,
                 history.EventType,
                 history.Comment,
                 history.PerformedAt,
                 history.PerformedByRole,
                 history.TargetDisplayName,
                 user.Email,
                 user.EmployeeProfile,
                 user.Person.PersonTranslations,
                 NotificationCategory = notification != null
                    ? notification.Category
                    : (NotificationCategory?)null,

                 NotificationFilterId = notification != null
                    ? notification.NotificationUserFilterId
                    : null,

                 UserCount = notification != null
                    ? notification.UserNotifications.Count
                    : 0
             };

        if (query.EntityType.HasValue && query.EntityType != EntityType.None)
            actionHistories = actionHistories.Where(a => a.EntityType == query.EntityType.Value);

        if (query.EventType.HasValue && query.EventType != HistoryEventType.None)
            actionHistories = actionHistories.Where(a => a.EventType == query.EventType.Value);

        if (!string.IsNullOrWhiteSpace(query.TargetDisplayName))
        {
            var targetName = query.TargetDisplayName.Trim().ToLower();
            actionHistories = actionHistories
                .Where(a => a.TargetDisplayName.ToLower().Contains(targetName));
        }

        if (!string.IsNullOrWhiteSpace(query.UserFirstName))
        {
            var firstName = query.UserFirstName.Trim().ToLower();
            actionHistories = actionHistories.Where(a =>
                (a.EmployeeProfile != null && a.EmployeeProfile.FirstName.ToLower().Contains(firstName)) ||
                (a.PersonTranslations != null && a.PersonTranslations.Any(t => t.FirstName.ToLower().Contains(firstName)))
            );
        }

        if (!string.IsNullOrWhiteSpace(query.UserLastName))
        {
            var lastName = query.UserLastName.Trim().ToLower();
            actionHistories = actionHistories.Where(a =>
                (a.EmployeeProfile != null && a.EmployeeProfile.LastName.ToLower().Contains(lastName)) ||
                (a.PersonTranslations != null && a.PersonTranslations.Any(t => t.LastName.ToLower().Contains(lastName)))
            );
        }

        if (!string.IsNullOrWhiteSpace(query.UserEmail))
        {
            var userEmail = query.UserEmail.Trim().ToLower();
            actionHistories = actionHistories
               .Where(a => a.Email.ToLower().Contains(userEmail));
        }

        if (DateTime.TryParse(query.FromDate, out var fromDate))
            actionHistories = actionHistories.Where(a => a.PerformedAt.Date >= fromDate.Date);

        if (DateTime.TryParse(query.ToDate, out var toDate))
            actionHistories = actionHistories.Where(a => a.PerformedAt.Date <= toDate.Date);

        var historiesPaged = await actionHistories.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var mappedItems = historiesPaged.Items.Select(history =>
        {
            string performedByUserFullName;
            if (history.EmployeeProfile != null)
            {
                performedByUserFullName = $"{history.EmployeeProfile.FirstName} {history.EmployeeProfile.LastName}";
            }
            else if (history.PersonTranslations != null && history.PersonTranslations.Any())
            {
                performedByUserFullName = TranslationHelper.GetFullName(history.PersonTranslations, langCode);
            }
            else
            {
                performedByUserFullName = "Superadmin";
            }

            NotificationDeliveryScope? deliveryScope = null;

            if (history.EntityType == EntityType.Notification)
            {
                var isTechnical = history.NotificationCategory == NotificationCategory.Technical;
                var isGroup = history.NotificationFilterId != null || history.UserCount > 1;

                deliveryScope = isTechnical
                    ? NotificationDeliveryScope.Technical
                    : isGroup
                        ? NotificationDeliveryScope.Group
                        : NotificationDeliveryScope.Personal;
            }

            return new ActionHistoryResponse
            {
                Id = history.Id,
                EntityId = history.EntityId,
                EntityType = history.EntityType,
                EventType = history.EventType,
                NotificationDeliveryScope = deliveryScope,
                TargetDisplayName = history.TargetDisplayName,
                Comment = history.Comment,
                PerformedByRole = history.PerformedByRole,
                PerformedByUser = performedByUserFullName,
                PerformedByUserEmail = history.Email,
                PerformedAt = history.PerformedAt
            };
        }).ToList();

        return new PaginatedList<ActionHistoryResponse>(
            mappedItems,
            historiesPaged.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
