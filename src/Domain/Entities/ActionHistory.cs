namespace ArtsakhApp.Domain.Entities;

[IgnoreAudit]
public class ActionHistory 
{
    public Guid Id { get; set; }
    public Guid EntityId { get; set; }
    public EntityType EntityType { get; set; } 
    public HistoryEventType EventType { get; set; } 
    public string? Comment { get; set; }
    public string? TargetDisplayName { get; set; }

    public string? PerformedByUserId { get; set; }
    public string? PerformedByRole { get; set; }

    public DateTimeOffset PerformedAt { get; set; } = DateTime.UtcNow;
}
