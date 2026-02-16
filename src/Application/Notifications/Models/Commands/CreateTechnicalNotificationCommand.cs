using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public record CreateTechnicalNotificationCommand(
    NotificationTargetUserType TargetUserType,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    List<NotificationTranslationDto> Translations);

public record NotificationTranslationDto(
    Language Language,
    string Title,
    string? Body
);
