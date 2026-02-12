using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Responses;

public record TechnicalNotificationDto(
    Guid Id,
    string Title,
    string? Body,
    DateTimeOffset Created,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate
);

