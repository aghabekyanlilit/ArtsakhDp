using ArtsakhApp.Application.Notifications.Models.Responses;

namespace ArtsakhApp.Application._Common.Interfaces;

public interface INotificationHub
{
    Task SendNotificationAsync(string userId, NotificationDto notification);
    Task SendNotificationsAsync(IEnumerable<string> userIds, NotificationDto notification);
    Task SendTechnicalNotificationsAsync(
        IEnumerable<string> userIds,
        NotificationDto notification);
    Task SendTechnicalNotificationExpiredAsync(IEnumerable<string> userIds, Guid notificationId);
}
