using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task<PaginatedList<UserNotificationResponse>> GetUserNotificationsAsync(
        GetUserNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.UserNotifications
            .AsNoTracking()
            .Where(un => un.UserId == currentUserService.Id
                         && un.Notification.Category != NotificationCategory.Technical);

        query = query.OrderBy(un => un.IsRead)
                        .ThenByDescending(un => un.Notification.Created);

        var projectedQuery = query
            .Include(un => un.Notification)
            .Select(un => new UserNotificationResponse
            {
                Id = un.Id,
                Title = un.Notification.Title,
                Body = un.Notification.Body,
                CreatedAt = un.Notification.Created,
                IsRead = un.IsRead
            });

        return await projectedQuery.PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }
}
