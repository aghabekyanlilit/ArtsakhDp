namespace ArtsakhApp.Application.Notifications.Models.Responses;

public record NotificationDto(
    Guid Id,
    string Title,
    string? Body,
    DateTimeOffset CreatedAt
);
