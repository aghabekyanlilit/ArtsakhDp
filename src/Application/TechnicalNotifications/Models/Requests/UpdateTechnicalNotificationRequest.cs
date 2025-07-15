namespace ArtsakhApp.Application.TechnicalNotifications.Models.Requests;

public record UpdateTechnicalNotificationRequest(string Title, string Body)
    : CreateTechnicalNotificationRequest(Title, Body);
