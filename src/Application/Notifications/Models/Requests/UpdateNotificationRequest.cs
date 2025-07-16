using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;

namespace ArtsakhApp.Application.Notifications.Models.Requests;

public record UpdateNotificationRequest(string Title, string Body)
    : CreateTechnicalNotificationRequest(Title, Body);
