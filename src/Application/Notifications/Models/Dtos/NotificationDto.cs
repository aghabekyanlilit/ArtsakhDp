using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Dtos;

public record NotificationDto(
    Guid Id,
    string Title,
    string? Body,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    NotificationCategory Category,
    Dictionary<string, object>? Params = null
);
