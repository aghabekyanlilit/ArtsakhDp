using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;

namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface IUserNotificationService
{
    Task<PaginatedList<UserNotificationResponse>> GetUserNotificationsAsync(GetUserNotificationsQuery request, CancellationToken cancellationToken);

    Task<PaginatedList<PersonalNotificationResponse>> GetPersonalNotificationsForUserAsync(GetUserNotificationsForUserQuery request, CancellationToken cancellationToken);

    Task<int> GetUnreadNotificationsCountAsync(CancellationToken cancellationToken);

    Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken);

    Task MarkAllAsReadAsync(CancellationToken cancellationToken);
}

