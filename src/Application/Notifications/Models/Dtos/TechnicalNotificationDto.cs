using ArtsakhApp.Application.Notifications.Models.Commands;

namespace ArtsakhApp.Application.Notifications.Models.Dtos;

public record TechnicalNotificationDto(
    Guid Id,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    IEnumerable<NotificationTranslationDto> Translations
);
