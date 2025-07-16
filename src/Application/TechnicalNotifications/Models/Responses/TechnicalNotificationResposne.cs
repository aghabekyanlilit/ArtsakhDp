namespace ArtsakhApp.Application.TechnicalNotifications.Models.Responses;

public record TechnicalNotificationResposne(Guid Id, string Title, string? Body, string? CreatedBy, DateTimeOffset Created);
