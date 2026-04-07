using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public record CreateNotificationByFilterCommand(
    string Title,
    string? Body,
    ISet<NotificationSendingType> SendingTypes,
    GetPeopleForNotificationQuery Query,
    Dictionary<string, object>? Params = null);
