namespace ArtsakhApp.Application._Common.Interfaces;

public interface ITechnicalNotificationScheduler
{
    Task ScheduleAsync(
            Guid notificationId,
            DateTimeOffset? startDate,
            DateTimeOffset? endDate,
            CancellationToken cancellationToken);
}
