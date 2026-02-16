using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class TechnicalNotificationResponse : BaseTechnicalNotificationResponse
{
    public NotificationTargetUserType TargetUserType { get; set; }
}
