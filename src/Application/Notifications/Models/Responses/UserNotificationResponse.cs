namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class UserNotificationResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = null!;
    public string? Body { get; init; }
    public bool IsRead { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
