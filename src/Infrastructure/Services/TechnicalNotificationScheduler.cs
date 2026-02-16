//using ArtsakhApp.Application._Common.Interfaces;
//using ArtsakhApp.Application._Common.Services;
//using Quartz;

//namespace ArtsakhApp.Infrastructure.Services;

//public class TechnicalNotificationScheduler : ITechnicalNotificationScheduler
//{
//    private readonly ISchedulerFactory _schedulerFactory;

//    public TechnicalNotificationScheduler(ISchedulerFactory schedulerFactory)
//    {
//        _schedulerFactory = schedulerFactory;
//    }

//    public async Task ScheduleAsync(
//        Guid notificationId,
//        DateTimeOffset? startDate,
//        DateTimeOffset? endDate,
//        CancellationToken cancellationToken)
//    {
//        var scheduler = await _schedulerFactory.GetScheduler(cancellationToken);

//        var now = DateTimeOffset.UtcNow;

//        var startAt = startDate ?? now;
//        if (startAt < now)
//            startAt = now;

//        var startJob = JobBuilder.Create<TechnicalNotificationDeliveryJob>()
//            .WithIdentity($"TechnicalNotification_Start_{notificationId}")
//            .UsingJobData("NotificationId", notificationId.ToString())
//            .Build();

//        var startTrigger = TriggerBuilder.Create()
//            .WithIdentity($"TechnicalNotification_StartTrigger_{notificationId}")
//            .StartAt(startAt.UtcDateTime)
//            .Build();

//        await scheduler.ScheduleJob(startJob, startTrigger, cancellationToken);

//        if (endDate.HasValue && endDate > now)
//        {
//            var endJob = JobBuilder.Create<TechnicalNotificationExpireJob>()
//                .WithIdentity($"TechnicalNotification_End_{notificationId}")
//                .UsingJobData("NotificationId", notificationId.ToString())
//                .Build();

//            var endTrigger = TriggerBuilder.Create()
//                .WithIdentity($"TechnicalNotification_EndTrigger_{notificationId}")
//                .StartAt(endDate.Value.UtcDateTime)
//                .Build();

//            await scheduler.ScheduleJob(endJob, endTrigger, cancellationToken);
//        }
//    }
//}
