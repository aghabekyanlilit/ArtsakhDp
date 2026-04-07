using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public record CreateNotificationByUsersCommand(
    string Title,
    string? Body,
    ISet<NotificationSendingType> SendingTypes,
    ISet<string> UserIds,
    Dictionary<string, object>? Params = null);
