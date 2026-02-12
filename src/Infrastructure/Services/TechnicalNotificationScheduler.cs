using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Services;
using Quartz;

namespace ArtsakhApp.Infrastructure.Services;

public class TechnicalNotificationScheduler : ITechnicalNotificationScheduler
{
    private readonly ISchedulerFactory _schedulerFactory;

    public TechnicalNotificationScheduler(ISchedulerFactory schedulerFactory)
    {
        _schedulerFactory = schedulerFactory;
    }

    public async Task ScheduleAsync(Guid notificationId, DateTimeOffset? startDate, CancellationToken cancellationToken)
    {
        var scheduler = await _schedulerFactory.GetScheduler(cancellationToken);

        var jobKey = new JobKey($"TechnicalNotification_{notificationId}");

        var startAt = startDate ?? DateTimeOffset.UtcNow;
        if (startAt < DateTimeOffset.UtcNow)
            startAt = DateTimeOffset.UtcNow;

        var trigger = TriggerBuilder.Create()
            .WithIdentity($"TechnicalNotificationTrigger_{notificationId}")
            .StartAt(startAt.UtcDateTime)
            .Build();

        var jobDetail = JobBuilder.Create<TechnicalNotificationDeliveryJob>()
            .WithIdentity(jobKey)
            .UsingJobData("NotificationId", notificationId.ToString())
            .Build();

        await scheduler.ScheduleJob(jobDetail, trigger, cancellationToken);
    }
}
