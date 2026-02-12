using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task<List<TechnicalNotificationResponse>> GetLastTechnicalNotificationsAsync(
        CancellationToken cancellationToken)
    {
        var notifications = await context.UserNotifications
            .AsNoTracking()
            .Where(un => un.UserId == currentUserService.Id && un.Notification.Category == NotificationCategory.Technical)
            .OrderByDescending(un => un.Notification.Created)
            .Take(5)
            .Select(un => new TechnicalNotificationResponse
            {
                Id = un.NotificationId,
                Title = un.Notification.Title,
                Body = un.Notification.Body,
                Created = un.Notification.Created,
                IsRead = un.IsRead
            })
            .ToListAsync(cancellationToken);

        return notifications;
    }
}
