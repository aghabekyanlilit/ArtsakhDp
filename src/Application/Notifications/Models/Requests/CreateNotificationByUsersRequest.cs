using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Requests;

public record CreateNotificationByUsersRequest(
    string Title,
    string? Body,
    ISet<NotificationSendingType> SendingTypes,
    ISet<string> UserIds);
