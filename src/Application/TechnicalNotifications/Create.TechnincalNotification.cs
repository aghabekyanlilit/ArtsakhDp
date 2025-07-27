using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService
{
    private const int BatchSize = 300;

    public async Task<Guid> CreateAsync(CreateTechnicalNotificationRequest request, CancellationToken cancellationToken)
    {
        var notification = CreateTechnicalNotificationEntity(request.Title, request.Body, request.SendingTypes);

        await context.TechnicalNotifications.AddAsync(notification, cancellationToken);

        await SendBatchTechnicalNotifications(notification, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return notification.Id;
    }

    private TechnicalNotification CreateTechnicalNotificationEntity(string title, string? body,
        ISet<NotificationSendingType> sendingTypes)
    {
        return new TechnicalNotification(title, body)
        {
            SendingTypes = sendingTypes.Distinct().Select(s => s.ToString()).ToList()
        };
    }

    private async Task SendBatchTechnicalNotifications(TechnicalNotification notification,
        CancellationToken cancellationToken)
    {
        var users = await context.Users
            .Where(u => u.DisableDate == null || u.DisableDate < DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        var batches = users
            .Chunk(BatchSize);

        foreach (var batch in batches)
        {
            var emails = batch.Select(n => n.Email!).ToList();

            try
            {
                await emailSenderService.SendEmailsAsync(emails, notification.Title, notification.Title,
                    notification.Body ?? string.Empty, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send batch emails - exception thrown");
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
