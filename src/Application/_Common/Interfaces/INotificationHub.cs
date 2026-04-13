using ArtsakhApp.Application.Notifications.Models.Dtos;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Interfaces;

public interface INotificationHub
{
    Task SendNotificationAsync(string userId, NotificationDto notification);
    Task SendNotificationsAsync(IEnumerable<string> userIds, NotificationDto notification);
    Task SendTechnicalNotificationStartedAsync(
        NotificationTargetUserType target,
        TechnicalNotificationDto notification);
    Task SendTechnicalNotificationUpdatedAsync(
        NotificationTargetUserType target,
        TechnicalNotificationDto notification);
    Task SendTechnicalNotificationDeletedAsync(
        NotificationTargetUserType target,
        Guid notificationId);
    Task SendTechnicalNotificationExpiredAsync(
        NotificationTargetUserType target,
        Guid notificationId);
}
