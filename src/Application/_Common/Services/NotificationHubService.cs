using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Dtos;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application._Common.Services;

public class NotificationHubService : INotificationHub
{
    private readonly IHubContext<HubService> _hubContext;

    public NotificationHubService(IHubContext<HubService> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendNotificationAsync(string userId, NotificationDto notification)
    {
        await _hubContext
            .Clients
            .User(userId)
            .SendAsync("ReceiveNotification", notification);
    }

    public async Task SendNotificationsAsync(IEnumerable<string> userIds, NotificationDto notification)
    {
        if (!userIds.Any())
            return;

        await _hubContext
            .Clients
            .Users(userIds)
            .SendAsync("ReceiveNotification", notification);
    }

    public async Task SendTechnicalNotificationStartedAsync(
        NotificationTargetUserType target,
        TechnicalNotificationDto notification)
    {
        if (target.HasFlag(NotificationTargetUserType.Employee))
        {
            await _hubContext.Clients
                .Group("Employees")
                .SendAsync("ReceiveTechnicalNotification", notification);
        }

        if (target.HasFlag(NotificationTargetUserType.Customer))
        {
            await _hubContext.Clients
                .Group("Customers")
                .SendAsync("ReceiveTechnicalNotification", notification);
        }
    }

    public async Task SendTechnicalNotificationUpdatedAsync(
        NotificationTargetUserType target,
        TechnicalNotificationDto notification)
    {
        if (target.HasFlag(NotificationTargetUserType.Employee))
        {
            await _hubContext.Clients
                .Group("Employees")
                .SendAsync("ReceiveTechnicalNotificationUpdate", notification);
        }

        if (target.HasFlag(NotificationTargetUserType.Customer))
        {
            await _hubContext.Clients
                .Group("Customers")
                .SendAsync("ReceiveTechnicalNotificationUpdate", notification);
        }
    }

    public async Task SendTechnicalNotificationDeletedAsync(
        NotificationTargetUserType target,
        Guid notificationId)
    {
        if (target.HasFlag(NotificationTargetUserType.Employee))
        {
            await _hubContext.Clients
                .Group("Employees")
                .SendAsync("ReceiveTechnicalNotificationDelete", notificationId);
        }

        if (target.HasFlag(NotificationTargetUserType.Customer))
        {
            await _hubContext.Clients
                .Group("Customers")
                .SendAsync("ReceiveTechnicalNotificationDelete", notificationId);
        }
    }

    public async Task SendTechnicalNotificationExpiredAsync(
        NotificationTargetUserType target,
        Guid notificationId)
    {
        if (target.HasFlag(NotificationTargetUserType.Employee))
        {
            await _hubContext.Clients
                .Group("Employees")
                .SendAsync("TechnicalNotificationExpired", notificationId);
        }

        if (target.HasFlag(NotificationTargetUserType.Customer))
        {
            await _hubContext.Clients
                .Group("Customers")
                .SendAsync("TechnicalNotificationExpired", notificationId);
        }
    }
}
