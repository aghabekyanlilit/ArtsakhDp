using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.Notifications.Models.Dtos;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Application.People.Queries;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.Notifications.Services;

public class NotificationCreator(
    IApplicationDbContext context,
    IEmailSenderService emailSenderService,
    ISmsSenderService smsSenderService,
    IPersonQueryService personQueryService,
    IActionHistoryService actionHistoryService,
    INotificationHub notificationHub,
    ICurrentUserService currentUserService,
    ILocalizerService localizerService)
    : INotificationCreator
{
    private const int BatchSize = 300;

    public async Task<Guid> CreateByFilterAsync(CreateNotificationByFilterCommand request,
        CancellationToken cancellationToken)
    {
        var users = personQueryService.GetUsersForNotification(request.Query);

        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes, request.Params);

        notification.Category = NotificationCategory.Personal;
        notification.TargetUserType = NotificationTargetUserType.Customer;

        notification.UserNotifications = await users
            .Where(u => u.User != null)
            .Select(u => new UserNotification(
                u.User!.Id,
                u.User.Email ?? string.Empty,
                u.User.PhoneNumber ?? string.Empty,
                notification.Id))
            .ToHashSetAsync(cancellationToken);

        if (notification.UserNotifications.Count == 0)
        {
            throw new RestApiResponseException("Cannot create a notification with no receivers.");
        }

        notification.NotificationUserFilter = new NotificationUserFilter()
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

        await SendBatchNotifications(notification, cancellationToken);

        await actionHistoryService.CreateAsync(
               entityId: notification.Id,
               entityType: EntityType.Notification,
               eventType: HistoryEventType.Created,
               targetDisplayName: notification.Title,
               cancellationToken: cancellationToken
           );

        return notification.Id;
    }

    public async Task<Guid> CreateByUsersAsync(CreateNotificationByUsersCommand request,
      CancellationToken cancellationToken)
    {
        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes, request.Params);

        notification.UserNotifications = await context.Users
            .Where(u => request.UserIds.Contains(u.Id))
            .Select(u => new UserNotification(u.Id, u.Email, u.PhoneNumber, notification.Id))
            .ToListAsync(cancellationToken);

        if (notification.UserNotifications.Count == 0)
        {
            throw new RestApiResponseException("Cannot create a notification with no receivers.");
        }

        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        await SendBatchNotifications(notification, cancellationToken);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Created,
            targetDisplayName: notification.Title,
            cancellationToken: cancellationToken
        );

        return notification.Id;
    }

    private Notification CreateNotificationEntity(string title, string? body, ISet<NotificationSendingType> sendingTypes, Dictionary<string, object>? parameters)
    {
        var sendingTypesList = sendingTypes
            .Select(s => s.ToString())
            .Distinct()
            .ToList();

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

    private async Task SendBatchNotifications(Notification notification, CancellationToken cancellationToken)
    {
        var batches = notification.UserNotifications.Chunk(BatchSize);

        foreach (var batch in batches)
        {
            var notificationDto = new NotificationDto(
                Id: notification.Id,
                Title: notification.Title,
                Body: notification.Body,
                CreatedAt: notification.Created,
                StartDate: notification.StartDate,
                EndDate: notification.EndDate,
                Category: notification.Category,
                Params: notification.Params
            );

            // 1. InApp
            if (notification.SendingTypes.Contains(NotificationSendingType.InApp.ToString()))
            {
                var userIds = batch.Select(u => u.UserId).ToList();
                await notificationHub.SendNotificationsAsync(userIds, notificationDto);

                foreach (var userNotification in batch)
                    userNotification.State = SendingState.Sent;
            }

            // 2 & 3. Email and SMS (Localized per user)
            var userIdsInBatch = batch.Select(u => u.UserId).ToList();
            var usersInBatch = await context.Users
                .AsNoTracking()
                .Where(u => userIdsInBatch.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.PreferredLanguage, cancellationToken);

            foreach (var userNotification in batch)
            {
                var preferredLang = usersInBatch.TryGetValue(userNotification.UserId, out var lang) ? lang : Language.Hy;
                
                // Determine Title and Body (Localized ONLY if it's an i18n key starting with 'nots.')
                var translation = notification.Translations.FirstOrDefault(t => t.Language == preferredLang);
                
                var title = translation?.Title ?? 
                            (notification.Title.StartsWith("nots.") 
                                ? localizerService.Get(preferredLang, notification.Title, notification.Params) 
                                : notification.Title);
                
                var body = translation?.Body ?? 
                           ((notification.Body?.StartsWith("nots.") == true) 
                               ? localizerService.Get(preferredLang, notification.Body ?? string.Empty, notification.Params) 
                                : notification.Body ?? string.Empty);

                // 2. Email
                if (notification.SendingTypes.Contains(NotificationSendingType.Email.ToString()) && !string.IsNullOrWhiteSpace(userNotification.UserEmail))
                {
                    var success = await emailSenderService.SendEmailsAsync(
                        new List<string> { userNotification.UserEmail },
                        title,
                        title,
                        body,
                        cancellationToken
                    );
                    userNotification.State = success ? SendingState.Sent : SendingState.Failed;
                }

                // 3. SMS
                if (notification.SendingTypes.Contains(NotificationSendingType.Sms.ToString()) && !string.IsNullOrWhiteSpace(userNotification.UserPhoneNumber))
                {
                    var smsMessage = SmsMessageTemplate.GetNotificationMessage(title, body);
                    var smsResult = await smsSenderService.SendMessage(userNotification.UserPhoneNumber, smsMessage);
                    // Note: If both Email and SMS are sent, the state reflects the last one. 
                    // In real scenarios, you might want separate states per channel.
                    userNotification.State = smsResult.Success ? SendingState.Sent : SendingState.Failed;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<Guid> CreateForUserAsync(CreateNotificationForUserCommand command, CancellationToken cancellationToken)
    {
        var notification = CreateNotificationEntity(command.Title, command.Body, command.SendingTypes, command.Params);

        notification.Category = NotificationCategory.Personal;
        notification.TargetUserType = NotificationTargetUserType.Customer;

        if (command.UserId == currentUserService.Id)
        {
            throw new RestApiResponseException("You cannot send a personal notification to yourself.");
        }

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == command.UserId, cancellationToken)
            ?? throw new ArgumentException($"User with Id {command.UserId} not found");

        notification.UserNotifications.Add(
                new UserNotification(user.Id, user.Email, user.UserName, notification.Id)
        );

        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        await SendBatchNotifications(notification, cancellationToken);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Created,
            targetDisplayName: notification.Title,
            cancellationToken: cancellationToken
        );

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
            SendingTypes = new List<string> { NotificationSendingType.InApp.ToString() },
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
                .Select(t => new NotificationTranslationDto(
                    t.Language,
                    t.Title,
                    t.Body
                ))
                .ToList()
        );

        await notificationHub.SendTechnicalNotificationStartedAsync(
            target: notification.TargetUserType,
            notification: technicalDto
        );

        // await technicalNotificationScheduler.ScheduleAsync(notification.Id, notification.StartDate, notification.EndDate, cancellationToken);

        await actionHistoryService.CreateAsync(
            entityId: notification.Id,
            entityType: EntityType.Notification,
            eventType: HistoryEventType.Created,
            targetDisplayName: defaultTranslation.Title,
            cancellationToken: cancellationToken
        );

        return notification.Id;
    }
}
