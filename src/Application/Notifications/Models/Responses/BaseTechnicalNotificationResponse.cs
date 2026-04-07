namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class BaseTechnicalNotificationResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Body { get; set; }
    public Dictionary<string, object>? Params { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public DateTimeOffset Created { get; set; }
    public NotificationStatus Status { get; set; }
}
public enum NotificationStatus
{
    Pending,
    Active,
    Expired
}
