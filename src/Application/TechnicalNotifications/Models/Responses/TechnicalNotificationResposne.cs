namespace ArtsakhApp.Application.TechnicalNotifications.Models.Responses;

public record TechnicalNotificationResposne(string Title, string? Body, string SenderId, DateTime Created);
