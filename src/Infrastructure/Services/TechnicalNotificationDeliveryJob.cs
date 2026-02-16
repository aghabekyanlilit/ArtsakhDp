using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace ArtsakhApp.Application._Common.Services;

public class TechnicalNotificationDeliveryJob : IJob
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TechnicalNotificationDeliveryJob> _logger;

    public TechnicalNotificationDeliveryJob(
        IServiceProvider serviceProvider,
        ILogger<TechnicalNotificationDeliveryJob> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        using var scope = _serviceProvider.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hub = scope.ServiceProvider.GetRequiredService<INotificationHub>();

        var notificationIdString = context.MergedJobDataMap.GetString("NotificationId");
        if (!Guid.TryParse(notificationIdString, out var notificationId))
        {
            _logger.LogWarning("Invalid NotificationId in job data.");
            return;
        }

        var notification = await db.Notifications
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == notificationId, context.CancellationToken);

        if (notification == null)
        {
            _logger.LogWarning("Notification {NotificationId} not found", notificationId);
            return;
        }

        var usersQuery = db.Users.AsNoTracking();

        if (notification.TargetUserType.HasFlag(NotificationTargetUserType.Employee))
            usersQuery = usersQuery.Where(u => u.EmployeeProfile != null);

        if (notification.TargetUserType.HasFlag(NotificationTargetUserType.Customer))
            usersQuery = usersQuery.Where(u => u.EmployeeProfile == null);

        const int batchSize = 1000;
        var page = 0;

        var shouldSendInApp = notification.SendingTypes
            .Contains(NotificationSendingType.InApp.ToString());

        var technicalDto = new NotificationDto(
            notification.Id,
            notification.Title,
            notification.Body,
            notification.Created,
            notification.StartDate,
            notification.EndDate,
            notification.Category
        );

        while (true)
        {
            var usersBatch = await usersQuery
                .OrderBy(u => u.Id)
                .Skip(page * batchSize)
                .Take(batchSize)
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.PhoneNumber
                })
                .ToListAsync(context.CancellationToken);

            if (usersBatch.Count == 0)
                break;

            var batchUserIds = usersBatch.Select(u => u.Id).ToList();

            var existingUserIds = await db.UserNotifications
                .Where(un =>
                    un.NotificationId == notification.Id &&
                    batchUserIds.Contains(un.UserId))
                .Select(un => un.UserId)
                .ToListAsync(context.CancellationToken);

            var usersToSend = usersBatch
                .Where(u => !existingUserIds.Contains(u.Id))
                .ToList();

            if (usersToSend.Count > 0)
            {
                var userIdsToSend = usersToSend
                    .Select(u => u.Id)
                    .ToList();

                var userNotifications = usersToSend
                    .Select(user => new UserNotification(
                        user.Id,
                        user.Email,
                        user.PhoneNumber,
                        notification.Id)
                    {
                        State = SendingState.Sent
                    })
                    .ToList();

                await db.UserNotifications
                    .AddRangeAsync(userNotifications, context.CancellationToken);

                await db.SaveChangesAsync(context.CancellationToken);

                if (shouldSendInApp)
                {
                    await hub.SendTechnicalNotificationsAsync(
                        userIdsToSend,
                        technicalDto);
                }
            }

            page++;
        }

        _logger.LogInformation(
            "Technical notification {NotificationId} delivery completed.",
            notificationId);
    }
}



