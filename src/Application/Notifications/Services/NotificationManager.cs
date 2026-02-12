using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public class NotificationManager(
    IApplicationDbContext context,
    IActionHistoryService actionHistoryService) : INotificationManager
{
    public async Task UpdateAsync(Guid id, UpdateNotificationCommand request, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .Include(n => n.NotificationUserFilter)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken) 
            ?? throw new NotFoundException(nameof(Notification), id);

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

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .Include(n => n.NotificationUserFilter)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken) 
            ?? throw new NotFoundException(nameof(Notification), id);

        context.Notifications.Remove(notification);
        await context.SaveChangesAsync(cancellationToken);
    }
}
