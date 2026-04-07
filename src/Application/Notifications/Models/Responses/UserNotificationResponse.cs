namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class UserNotificationResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = null!;
    public string? Body { get; init; }
    public Dictionary<string, object>? Params { get; set; }
    public bool IsRead { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public enum NotificationFilterType
{
    All = 0,
    Unread = 1
}
