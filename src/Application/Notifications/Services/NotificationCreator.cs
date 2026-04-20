using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.Notifications.Models.Dtos;
using ArtsakhApp.Application.People.Queries;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.Notifications.Services;

public class NotificationCreator(
    IApplicationDbContext context,
    IPersonQueryService personQueryService,
    IActionHistoryService actionHistoryService,
    INotificationHub notificationHub,
    ICurrentUserService currentUserService,
    INotificationJobQueue notificationJobQueue)
    : INotificationCreator
{
    private const int InsertBatchSize = 1000;

    public async Task<Guid> CreateByFilterAsync(
        CreateNotificationByFilterCommand request,
        CancellationToken cancellationToken)
    {
        var hasRecipients = await personQueryService.GetUsersForNotification(request.Query)
            .AnyAsync(p => p.User != null, cancellationToken);

        if (!hasRecipients)
            throw new RestApiResponseException("Cannot create a notification with no receivers.");

        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes, request.Params);
        notification.Category = NotificationCategory.Personal;
        notification.TargetUserType = NotificationTargetUserType.Customer;
        notification.NotificationUserFilter = new NotificationUserFilter
        {
            BirthdateStart = request.Query.BirthdateStart,
            BirthdateEnd = request.Query.BirthdateEnd,
            Gender = request.Query.Gender,
            Status = request.Query.Status,
            RegistrationAddressRepublicId = request.Query.RegistrationAddressRepublicId,
            RegistrationAddressProvinceId = request.Query.RegistrationAddressProvinceId,
            RegistrationAddressCommunityId = request.Query.RegistrationAddressCommunityId,
            ResidentialAddressRepublicId = request.Query.ResidentialAddressRepublicId,
            ResidentialAddressProvinceId = request.Query.ResidentialAddressProvinceId,
            ResidentialAddressCommunityId = request.Query.ResidentialAddressCommunityId,
            BirthplaceRepublicId = request.Query.BirthplaceRepublicId,
            BirthplaceProvinceId = request.Query.BirthplaceProvinceId,
            BirthplaceCommunityId = request.Query.BirthplaceCommunityId
        };

        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();

        Guid? lastPersonId = null;
        while (true)
        {
            var pageQuery = personQueryService.GetUsersForNotification(request.Query)
                .Where(p => p.User != null && (!lastPersonId.HasValue || p.Id > lastPersonId.Value))
                .OrderBy(p => p.Id)
                .Select(p => new { p.Id, UserId = p.User!.Id, Email = p.User.Email, Phone = p.User.UserName })
                .Take(InsertBatchSize);

            var batch = await pageQuery.ToListAsync(cancellationToken);

            if (batch.Count == 0) break;

            var userNotifications = batch
                .Select(u => new UserNotification(u.UserId, u.Email, u.Phone, notification.Id))
                .ToList();

            await context.UserNotifications.AddRangeAsync(userNotifications, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();

            lastPersonId = batch[^1].Id;
            if (batch.Count < InsertBatchSize) break;
        }

        EnqueueNotificationSend(notification.Id);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Created,
            targetDisplayName: notification.Title,
            cancellationToken: cancellationToken);

        return notification.Id;
    }

    public async Task<Guid> CreateByUsersAsync(
        CreateNotificationByUsersCommand request,
        CancellationToken cancellationToken)
    {
        var uniqueIds = request.UserIds.Distinct().ToArray();

        var hasValidUsers = await context.Users
            .AnyAsync(u => uniqueIds.Contains(u.Id), cancellationToken);

        if (!hasValidUsers)
            throw new RestApiResponseException("Cannot create a notification with no receivers.");

        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes, request.Params);

        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();

        foreach (var batchIds in uniqueIds.Chunk(InsertBatchSize))
        {
            var userNotifications = await context.Users
                .Where(u => batchIds.Contains(u.Id))
                .Select(u => new UserNotification(u.Id, u.Email, u.PhoneNumber, notification.Id))
                .ToListAsync(cancellationToken);

            if (userNotifications.Count > 0)
            {
                await context.UserNotifications.AddRangeAsync(userNotifications, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
                context.ChangeTracker.Clear();
            }
        }

        EnqueueNotificationSend(notification.Id);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Created,
            targetDisplayName: notification.Title,
            cancellationToken: cancellationToken);

        return notification.Id;
    }

    public async Task<Guid> CreateForUserAsync(
        CreateNotificationForUserCommand command,
        CancellationToken cancellationToken)
    {
        if (command.UserId == currentUserService.Id)
            throw new RestApiResponseException("You cannot send a personal notification to yourself.");

        var user = await context.Users
            .Where(u => u.Id == command.UserId)
            .Select(u => new { u.Id, u.Email, u.UserName })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ArgumentException($"User with Id {command.UserId} not found");

        var notification = CreateNotificationEntity(command.Title, command.Body, command.SendingTypes, command.Params);
        notification.Category = NotificationCategory.Personal;
        notification.TargetUserType = NotificationTargetUserType.Customer;

        notification.UserNotifications.Add(new UserNotification(user.Id, user.Email, user.UserName, notification.Id));

        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        EnqueueNotificationSend(notification.Id);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Created,
            targetDisplayName: notification.Title,
            cancellationToken: cancellationToken);

        return notification.Id;
    }

    public async Task<Guid> CreateTechnicalAsync(
        CreateTechnicalNotificationCommand command,
        CancellationToken cancellationToken)
    {
        var defaultLanguage = Language.En;
        var defaultTranslation = command.Translations.FirstOrDefault(t => t.Language == defaultLanguage)
                                 ?? command.Translations.First();

        var notification = new Notification
        {
            Category = NotificationCategory.Technical,
            Title = defaultTranslation.Title,
            Body = defaultTranslation.Body,
            TargetUserType = command.TargetUserType,
            SendingTypes = [NotificationSendingType.InApp.ToString()],
            StartDate = command.StartDate?.UtcDateTime,
            EndDate = command.EndDate?.UtcDateTime,
            Translations = command.Translations.Select(t => new NotificationTranslation
            {
                Language = t.Language,
                Title = t.Title,
                Body = t.Body
            }).ToList()
        };

        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var technicalDto = new TechnicalNotificationDto(
            Id: notification.Id,
            CreatedAt: notification.Created,
            StartDate: notification.StartDate,
            EndDate: notification.EndDate,
            Translations: notification.Translations
                .Select(t => new NotificationTranslationDto(t.Language, t.Title, t.Body))
                .ToList()
        );

        await notificationHub.SendTechnicalNotificationStartedAsync(
            target: notification.TargetUserType,
            notification: technicalDto);

        // await technicalNotificationScheduler.ScheduleAsync(notification.Id, notification.StartDate, notification.EndDate, cancellationToken);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Created,
            targetDisplayName: defaultTranslation.Title,
            cancellationToken: cancellationToken);

        return notification.Id;
    }

    private Notification CreateNotificationEntity(
        string title,
        string? body,
        ISet<NotificationSendingType> sendingTypes,
        Dictionary<string, object>? parameters)
    {
        var sendingTypesList = sendingTypes.Select(s => s.ToString()).Distinct().ToList();

        if (!sendingTypesList.Contains(NotificationSendingType.InApp.ToString()))
            sendingTypesList.Add(NotificationSendingType.InApp.ToString());

        return new Notification
        {
            Title = title,
            Body = body,
            Params = parameters,
            SendingTypes = sendingTypesList
        };
    }

    private void EnqueueNotificationSend(Guid notificationId)
        => notificationJobQueue.Enqueue(notificationId);
}
