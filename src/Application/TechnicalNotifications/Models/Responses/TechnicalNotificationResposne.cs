namespace ArtsakhApp.Application.TechnicalNotifications.Models.Responses;

public record TechnicalNotificationResposne(Guid Id, string Title, string? Body, string SenderId, DateTime Created);
