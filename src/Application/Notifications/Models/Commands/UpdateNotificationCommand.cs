using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public record UpdateNotificationCommand(string Title, string Body);
