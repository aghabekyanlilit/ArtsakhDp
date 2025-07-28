using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.TechnicalNotifications.Models.Requests;

public record CreateTechnicalNotificationRequest(
    string Title,
    string Body,
    ISet<NotificationSendingType> SendingTypes
);
