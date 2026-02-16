//using ArtsakhApp.Application._Common.Interfaces;
//using ArtsakhApp.Application.DbContexts;
//using ArtsakhApp.Application.Notifications.Models.Responses;
//using ArtsakhApp.Domain.Enums;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.Extensions.DependencyInjection;
//using Microsoft.Extensions.Logging;
//using Quartz;

//namespace ArtsakhApp.Application._Common.Services;

//public class TechnicalNotificationDeliveryJob : IJob
//{
//    private readonly IServiceProvider _serviceProvider;
//    private readonly ILogger<TechnicalNotificationDeliveryJob> _logger;

//    public TechnicalNotificationDeliveryJob(
//        IServiceProvider serviceProvider,
//        ILogger<TechnicalNotificationDeliveryJob> logger)
//    {
//        _serviceProvider = serviceProvider;
//        _logger = logger;
//    }

//    public async Task Execute(IJobExecutionContext context)
//    {
//        using var scope = _serviceProvider.CreateScope();

//        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
//        var hub = scope.ServiceProvider.GetRequiredService<INotificationHub>();

//        var notificationIdString = context.MergedJobDataMap.GetString("NotificationId");
//        if (!Guid.TryParse(notificationIdString, out var notificationId))
//        {
//            _logger.LogWarning("Invalid NotificationId in job data.");
//            return;
//        }

//        var notification = await db.Notifications
//            .AsNoTracking()
//            .FirstOrDefaultAsync(n => n.Id == notificationId, context.CancellationToken);

//        if (notification == null)
//        {
//            _logger.LogWarning("Notification {NotificationId} not found", notificationId);
//            return;
//        }

//        if (!notification.SendingTypes.Contains(NotificationSendingType.InApp.ToString()))
//        {
//            _logger.LogInformation(
//                "Notification {NotificationId} does not have InApp sending type, skipping.", notificationId);
//            return;
//        }

//        var technicalDto = new NotificationDto(
//            notification.Id,
//            notification.Title,
//            notification.Body,
//            notification.Created,
//            notification.StartDate,
//            notification.EndDate,
//            notification.Category
//        );

//        try
//        {
//            await hub.SendTechnicalNotificationStartedAsync(notification.TargetUserType, technicalDto);

//            _logger.LogInformation(
//                "Technical notification {NotificationId} sent to groups {Target}.",
//                notificationId,
//                notification.TargetUserType);
//        }
//        catch (Exception ex)
//        {
//            _logger.LogError(ex, "Failed to send technical notification {NotificationId}", notificationId);
//        }
//    }
//}




