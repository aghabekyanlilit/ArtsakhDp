using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.Notifications.Models.Dtos;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public class NotificationManager(
    IApplicationDbContext context,
    IActionHistoryService actionHistoryService,
    INotificationHub notificationHub) : INotificationManager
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

    public async Task UpdateTechnicalAsync(Guid id, UpdateTechnicalNotificationCommand request,
        CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
                               .Include(n => n.Translations)
                               .FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
                           ?? throw new NotFoundException(nameof(Notification), id);

        var defaultLanguage = Language.En;
        var defaultTranslation = request.Translations.FirstOrDefault(t => t.Language == defaultLanguage)
                                 ?? request.Translations.First();

        notification.TargetUserType = request.TargetUserType;
        notification.StartDate = request.StartDate?.UtcDateTime;
        notification.EndDate = request.EndDate?.UtcDateTime;
        notification.Title = defaultTranslation.Title;
        notification.Body = defaultTranslation.Body;

        notification.Translations.Clear();
        notification.Translations = request.Translations.Select(t => new NotificationTranslation
        {
            Language = t.Language,
            Title = t.Title,
            Body = t.Body,
            NotificationId = notification.Id
        }).ToList();

        await context.SaveChangesAsync(cancellationToken);

        var technicalDto = new TechnicalNotificationDto(
            Id: notification.Id,
            CreatedAt: notification.Created,
            StartDate: notification.StartDate,
            EndDate: notification.EndDate,
            Translations: notification.Translations
                .Select(t => new NotificationTranslationDto(
                    t.Language,
                    t.Title,
                    t.Body
                ))
                .ToList()
        );

        await notificationHub.SendTechnicalNotificationUpdatedAsync(
            target: notification.TargetUserType,
            notification: technicalDto
        );

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Updated,
            targetDisplayName: defaultTranslation.Title,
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

    public async Task DeleteTechnicalAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
                               .FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
                           ?? throw new NotFoundException(nameof(Notification), id);

        var target = notification.TargetUserType;
        var title = notification.Title;

        context.Notifications.Remove(notification);
        await context.SaveChangesAsync(cancellationToken);

        await notificationHub.SendTechnicalNotificationDeletedAsync(target, id);

        await actionHistoryService.CreateAsync(
            entityId: id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Deleted,
            targetDisplayName: title,
            cancellationToken: cancellationToken
        );
    }
}
