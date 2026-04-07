using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Responses;

public record NotificationResponse(
    Guid Id,
    string Title,
    string? Body,
    string? CreatedBy,
    DateTimeOffset Created,
    int? ReceiversCount,
    IEnumerable<NotificationSendingType> SendingTypes,
    NotificationUserFilterResponse? UserFilter = null,
    Dictionary<string, object>? Params = null
);
