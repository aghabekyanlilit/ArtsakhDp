using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Requests;

public record CreateNotificationByFilterRequest(
    string Title,
    string? Body,
    ISet<NotificationSendingType> SendingTypes,
    GetPeopleForNotificationQuery Query);
