using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public record CreateNotificationForUserCommand(
    string UserId,
    string Title,
    string? Body,
    ISet<NotificationSendingType> SendingTypes);
