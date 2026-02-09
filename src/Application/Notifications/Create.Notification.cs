using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    private const int BatchSize = 300;

    public async Task<Guid> CreateByFilterAsync(CreateNotificationByFilterCommand request,
        CancellationToken cancellationToken)
    {
        var users = personQueryService.GetUsersForNotification(request.Query);

        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes);

        notification.UserNotifications = await users
         .Where(u => u.User != null)
         .Select(u => new UserNotification(
             u.User!.Id,
             u.User.Email ?? string.Empty,
             u.User.PhoneNumber ?? string.Empty,
             notification.Id))
         .ToHashSetAsync(cancellationToken);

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
        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes);

        notification.UserNotifications = await context.Users
            .Where(u => request.UserIds.Contains(u.Id))
            .Select(u => new UserNotification(u.Id, u.Email, u.PhoneNumber, notification.Id))
            .ToListAsync(cancellationToken);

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

    private Notification CreateNotificationEntity(string title, string? body,
        ISet<NotificationSendingType> sendingTypes)
    {
        return new Notification(title, body)
        {
            SendingTypes = sendingTypes.Distinct().Select(s => s.ToString()).ToList()
        };
    }

    private async Task SendBatchNotifications(Notification notification, CancellationToken cancellationToken)
    {
        var batches = notification.UserNotifications.Chunk(BatchSize);

        foreach (var batch in batches)
        {
            var emails = batch.Select(n => n.UserEmail!).ToList();

            try
            {
                var isSuccess = await emailSenderService.SendEmailsAsync(emails, notification.Title, notification.Title,
                    notification.Body ?? string.Empty, cancellationToken);

                if (!isSuccess)
                {
                    foreach (var item in batch)
                    {
                        logger.LogError("Failed to send batch emails - no exception thrown");
                        item.State = SendingState.Failed;
                    }

                    continue;
                }

                foreach (var item in batch)
                {
                    item.State = SendingState.Sent;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send batch emails - exception thrown");
                foreach (var item in batch)
                {
                    item.State = SendingState.Failed;
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
