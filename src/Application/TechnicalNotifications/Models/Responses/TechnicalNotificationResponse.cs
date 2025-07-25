namespace ArtsakhApp.Application.TechnicalNotifications.Models.Responses;

public record TechnicalNotificationResponse(Guid Id, string Title, string? Body, string? CreatedBy, DateTimeOffset Created);
