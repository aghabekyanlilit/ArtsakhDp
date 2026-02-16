using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Quartz;

namespace ArtsakhApp.Infrastructure.Services;

public class TechnicalNotificationExpireJob : IJob
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TechnicalNotificationExpireJob> _logger;

    public TechnicalNotificationExpireJob(IServiceProvider serviceProvider, ILogger<TechnicalNotificationExpireJob> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        using var scope = _serviceProvider.CreateScope();
        var hub = scope.ServiceProvider.GetRequiredService<INotificationHub>();

        var notificationIdString = context.MergedJobDataMap.GetString("NotificationId");
        if (!Guid.TryParse(notificationIdString, out var notificationId))
        {
            _logger.LogWarning("Invalid NotificationId in job data.");
            return;
        }

        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var notification = await db.Notifications
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == notificationId, context.CancellationToken);

        if (notification == null)
        {
            _logger.LogWarning("Notification {NotificationId} not found", notificationId);
            return;
        }

        try
        {
            await hub.SendTechnicalNotificationExpiredAsync(notification.TargetUserType, notificationId);

            _logger.LogInformation(
                "Technical notification {NotificationId} expired for groups {Target}.",
                notificationId,
                notification.TargetUserType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send expiration for technical notification {NotificationId}", notificationId);
        }
    }
}
