using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ActionHistories.Models.Responses;
public class ActionHistoryResponse
{
    public Guid Id { get; set; }
    public Guid EntityId { get; set; }
    public EntityType EntityType { get; set; }
    public HistoryEventType EventType { get; set; }
    public NotificationDeliveryScope? NotificationDeliveryScope { get; set; }
    public string? TargetDisplayName { get; set; }
    public string? Comment { get; set; }
    public string? PerformedByRole { get; set; }
    public string PerformedByUser { get; set; }
    public string PerformedByUserEmail { get; set; }
    public DateTimeOffset PerformedAt { get; set; }
}

public enum NotificationDeliveryScope
{
    Personal = 1,
    Group = 2,
    Technical = 3
}
