namespace ArtsakhApp.Domain.Entities;
public class VerificationStatusHistory
{
    public Guid Id { get; set; }
    public Guid EntityId { get; set; }
    public VerificationEntityType EntityType { get; set; }
    public VerificationStatus OldStatus { get; set; }
    public VerificationStatus NewStatus { get; set; }
    public string? Comment { get; set; }
    public string ChangedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTime.UtcNow;
}
