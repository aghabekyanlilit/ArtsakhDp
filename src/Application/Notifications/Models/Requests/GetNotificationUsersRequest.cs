using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Requests;

public class GetNotificationPeopleRequest() : PaginatedQuery
{
    public Guid NotificationId { get; set; }
    public Language? Language { get; set; }
};
