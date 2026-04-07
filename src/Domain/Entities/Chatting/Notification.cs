namespace ArtsakhApp.Domain.Entities.Chatting;

public class Notification : BaseAuditableEntity
{
    public string Title { get; set; }
    public string? Body { get; set; }
    public Dictionary<string, object>? Params { get; set; }

    public NotificationCategory Category { get; set; }

    public NotificationTargetUserType TargetUserType { get; set; }

    public ICollection<string> SendingTypes { get; set; } = new List<string>();
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }

    public Guid? NotificationUserFilterId { get; set; }
    public NotificationUserFilter? NotificationUserFilter { get; set; }

    public ICollection<UserNotification> UserNotifications { get; set; } = new List<UserNotification>();
    public ICollection<NotificationTranslation> Translations { get; set; } = new List<NotificationTranslation>();
}
