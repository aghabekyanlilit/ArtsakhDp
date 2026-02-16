using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Responses;

namespace ArtsakhApp.Application.Notifications.Models.Queries;

public class GetUserNotificationsQuery : PaginatedQuery
{
    public byte SkipCount { get; init; }
    public NotificationFilterType Filter { get; init; }
}
