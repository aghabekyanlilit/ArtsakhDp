namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class TechnicalNotificationResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Body { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public DateTimeOffset Created { get; set; }
    public bool IsRead { get; set; }
    public NotificationStatus Status { get; set; }
}

public enum NotificationStatus
{
    Pending,
    Active,
    Expired
}
