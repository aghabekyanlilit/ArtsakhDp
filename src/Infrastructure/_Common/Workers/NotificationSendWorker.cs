using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Infrastructure._Common.Workers;

public class NotificationSendWorker(
    INotificationJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<NotificationSendWorker> logger) : BackgroundService
{
    private static readonly SemaphoreSlim Semaphore = new(initialCount: 3, maxCount: 3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notificationId in queue.DequeueAllAsync(stoppingToken))
        {
            _ = ProcessAsync(notificationId, stoppingToken);
        }
    }

    private async Task ProcessAsync(Guid notificationId, CancellationToken stoppingToken)
    {
        // Respect shutdown before starting; once started, always complete
        await Semaphore.WaitAsync(stoppingToken);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<INotificationSendService>();
            await sender.SendBatchNotificationsAsync(notificationId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Background notification send failed for {NotificationId}", notificationId);
        }
        finally
        {
            Semaphore.Release();
        }
    }
}
