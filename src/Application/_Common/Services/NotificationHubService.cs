using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Responses;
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

    public async Task SendTechnicalNotificationsAsync(
        IEnumerable<string> userIds,
        NotificationDto notification)
    {
        await _hubContext
            .Clients
            .Users(userIds)
            .SendAsync("ReceiveTechnicalNotification", notification);
    }
    public async Task SendTechnicalNotificationExpiredAsync(
        IEnumerable<string> userIds,
        Guid notificationId)
    {
        await _hubContext
            .Clients
            .Users(userIds)
            .SendAsync("TechnicalNotificationExpired", notificationId);
    }
}
