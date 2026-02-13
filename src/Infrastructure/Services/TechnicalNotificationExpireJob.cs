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

    public TechnicalNotificationExpireJob(
        IServiceProvider serviceProvider,
        ILogger<TechnicalNotificationExpireJob> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        using var scope = _serviceProvider.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var hub = scope.ServiceProvider.GetRequiredService<INotificationHub>();

        var notificationIdString =
            context.MergedJobDataMap.GetString("NotificationId");

        if (!Guid.TryParse(notificationIdString, out var notificationId))
            return;

        const int batchSize = 1000; 
        var page = 0;

        while (true)
        {
            var userIdsBatch = await db.UserNotifications
                .Where(un => un.NotificationId == notificationId)
                .OrderBy(un => un.UserId)
                .Skip(page * batchSize)
                .Take(batchSize)
                .Select(un => un.UserId)
                .ToListAsync(context.CancellationToken);

            if (userIdsBatch.Count == 0)
                break;

            await hub.SendTechnicalNotificationExpiredAsync(userIdsBatch, notificationId);

            page++;
        }

        _logger.LogInformation(
            "Technical notification {NotificationId} expired and sent to users in batches.",
            notificationId);
    }
}
