using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task UpdateAsync(Guid id, UpdateNotificationCommand request, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        
        notification.Body = request.Body;
        notification.Title = request.Title;
        
        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Updated,
            targetDisplayName: notification.Title,
            cancellationToken: cancellationToken
        );
    }
}
