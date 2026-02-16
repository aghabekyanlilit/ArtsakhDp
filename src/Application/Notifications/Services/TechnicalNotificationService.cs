using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public class TechnicalNotificationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : ITechnicalNotificationService
{
    public async Task<List<TechnicalNotificationResponse>> GetActiveTechnicalNotificationsAsync(
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var notifications = await context.UserNotifications
            .AsNoTracking()
            .Where(un => un.UserId == currentUserService.Id
                         && un.Notification.Category == NotificationCategory.Technical
                         && (un.Notification.StartDate == null || un.Notification.StartDate <= now)
                         && (un.Notification.EndDate == null || un.Notification.EndDate >= now))
            .OrderByDescending(un => un.Notification.StartDate)
            .Select(un => new TechnicalNotificationResponse
            {
                Id = un.NotificationId,
                Title = un.Notification.Title,
                Body = un.Notification.Body,
                Created = un.Notification.Created,
                IsRead = un.IsRead,
                StartDate = un.Notification.StartDate,
                EndDate = un.Notification.EndDate
            })
            .ToListAsync(cancellationToken);

        return notifications;
    }

    public async Task<PaginatedList<TechnicalNotificationResponse>> GetPaginatedTechnicalNotificationsAsync(
        GetTechnicalNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var query = context.Notifications
            .AsNoTracking()
            .Where(n => n.Category == NotificationCategory.Technical)
            .OrderByDescending(n => n.Created)
            .Select(n => new TechnicalNotificationResponse
            {
                Id = n.Id,
                Title = n.Title,
                Body = n.Body,
                Created = n.Created,
                StartDate = n.StartDate,
                EndDate = n.EndDate,
                Status =
                    n.StartDate.HasValue && now < n.StartDate.Value
                        ? NotificationStatus.Pending
                        : n.EndDate.HasValue && now > n.EndDate.Value
                            ? NotificationStatus.Expired
                            : NotificationStatus.Active
            });

        return await query.PaginatedListAsync(
            request.PageNumber,
            request.PageSize,
            cancellationToken);
    }
}
