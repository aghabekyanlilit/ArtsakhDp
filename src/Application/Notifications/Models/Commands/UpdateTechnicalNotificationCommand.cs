using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public record UpdateTechnicalNotificationCommand(
    NotificationTargetUserType TargetUserType,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    List<NotificationTranslationDto> Translations);
