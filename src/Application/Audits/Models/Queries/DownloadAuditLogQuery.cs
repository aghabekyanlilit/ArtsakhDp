namespace ArtsakhApp.Application.Audits.Models.Queries;
public class DownloadAuditLogQuery
{
    public string? DateFrom { get; set; }
    public string? DateTo { get; set; }
    public string? TableName { get; set; }
}
