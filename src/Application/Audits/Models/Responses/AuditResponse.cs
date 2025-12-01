namespace ArtsakhApp.Application.Audits.Models.Responses;
public class AuditResponse
{
    public Guid Id { get; set; }
    public string? TableName { get; set; }
    public DateTimeOffset LoggedAt { get; set; }
    public string KeyValues { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
}
