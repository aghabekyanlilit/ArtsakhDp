using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications.Models.Dtos;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public interface INotificationSendService
{
    Task SendBatchNotificationsAsync(Guid notificationId, CancellationToken cancellationToken);
}

public class NotificationSendService : INotificationSendService
{
    private const int BatchSize = 300;

    private readonly IApplicationDbContext context;
    private readonly IEmailSenderService emailSenderService;
    private readonly ISmsSenderService smsSenderService;
    private readonly INotificationHub notificationHub;

    public NotificationSendService(
        IApplicationDbContext context,
        IEmailSenderService emailSenderService,
        ISmsSenderService smsSenderService,
        INotificationHub notificationHub)
    {
        this.context = context;
        this.emailSenderService = emailSenderService;
        this.smsSenderService = smsSenderService;
        this.notificationHub = notificationHub;
    }

    public async Task SendBatchNotificationsAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .Include(n => n.Translations)
            .Include(n => n.UserNotifications)
            .FirstOrDefaultAsync(n => n.Id == notificationId, cancellationToken);

        if (notification == null || notification.UserNotifications.Count == 0)
        {
            return;
        }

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

            if (notification.SendingTypes.Contains(NotificationSendingType.InApp.ToString()))
            {
                var userIds = batch.Select(u => u.UserId).ToList();
                await notificationHub.SendNotificationsAsync(userIds, notificationDto);

                foreach (var userNotification in batch)
                {
                    userNotification.State = SendingState.Sent;
                }
            }

            var userIdsInBatch = batch.Select(u => u.UserId).ToList();
            var usersInBatch = await context.Users
                .AsNoTracking()
                .Where(u => userIdsInBatch.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.PreferredLanguage, cancellationToken);

            foreach (var userNotification in batch)
            {
                var preferredLang = usersInBatch.TryGetValue(userNotification.UserId, out var lang) ? lang : Language.Hy;
                var translation = notification.Translations.FirstOrDefault(t => t.Language == preferredLang);

                var title = translation?.Title ?? NotificationTemplates.Get(preferredLang, notification.Title, notification.Params) ?? notification.Title;
                var body = translation?.Body ?? NotificationTemplates.Get(preferredLang, notification.Body ?? string.Empty, notification.Params) ?? notification.Body ?? string.Empty;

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

                if (notification.SendingTypes.Contains(NotificationSendingType.Sms.ToString()) && !string.IsNullOrWhiteSpace(userNotification.UserPhoneNumber))
                {
                    var smsMessage = SmsMessageTemplate.GetNotificationMessage(title, body);
                    var smsResult = await smsSenderService.SendMessage(userNotification.UserPhoneNumber, smsMessage);
                    userNotification.State = smsResult.Success ? SendingState.Sent : SendingState.Failed;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
