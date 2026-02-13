using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Notifications.Models.Queries;

public class GetUserNotificationsQuery : PaginatedQuery
{
    public byte SkipCount { get; init; }
}
