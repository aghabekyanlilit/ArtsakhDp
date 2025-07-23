using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Requests;

public class GetPaginatedNotificationRequest : PaginatedQuery
{
    public string? Title { get; set; }
    public string? CreatedStart { get; set; }
    public string? CreatedEnd { get; set; }
    public ICollection<NotificationSendingType> NotificationSendingTypes { get; set; }
};
