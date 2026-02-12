namespace ArtsakhApp.Application._Common.Interfaces;

public interface ITechnicalNotificationScheduler
{
    Task ScheduleAsync(Guid notificationId, CancellationToken cancellationToken);
}
