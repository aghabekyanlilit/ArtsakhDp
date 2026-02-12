using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public record CreateTechnicalNotificationCommand(
    string Title,
    string? Body,
    NotificationTargetUserType TargetUserType,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate);
