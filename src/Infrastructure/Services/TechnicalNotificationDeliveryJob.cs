using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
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

    public TechnicalNotificationDeliveryJob(IServiceProvider serviceProvider,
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
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSenderService>();

        var notificationId = Guid.Parse(context.MergedJobDataMap.GetString("NotificationId")!);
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
        int page = 0;

        while (true)
        {
            var usersBatch = await usersQuery
                .OrderBy(u => u.Id)
                .Skip(page * batchSize)
                .Take(batchSize)
                .Select(u => new { u.Id, u.Email, u.PhoneNumber })
                .ToListAsync(context.CancellationToken);

            if (!usersBatch.Any()) break;

            var existingUserIds = await db.UserNotifications
                .Where(un => un.NotificationId == notification.Id &&
                             usersBatch.Select(u => u.Id).Contains(un.UserId))
                .Select(un => un.UserId)
                .ToListAsync(context.CancellationToken);

            var usersToSend = usersBatch.Where(u => !existingUserIds.Contains(u.Id)).ToList();

            if (!usersToSend.Any())
            {
                page++;
                continue;
            }

            var userNotifications = new List<UserNotification>();

            foreach (var user in usersToSend)
            {
                if (notification.SendingTypes.Contains(NotificationSendingType.InApp.ToString()))
                {
                    await hub.SendTechnicalNotificationAsync(user.Id,
                        new TechnicalNotificationDto(
                            notification.Id,
                            notification.Title,
                            notification.Body,
                            notification.Created,
                            notification.StartDate,
                            notification.EndDate)
                        );
                }

                userNotifications.Add(new UserNotification(
                    user.Id,
                    user.Email,
                    user.PhoneNumber,
                    notification.Id)
                {
                    State = SendingState.Sent
                });
            }

            await db.UserNotifications.AddRangeAsync(userNotifications, context.CancellationToken);
            await db.SaveChangesAsync(context.CancellationToken);

            page++;
        }
    }
}


