using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Audits.Models.Queries;
public class GetAuditLogQuery : PaginatedQuery
{
    public string? Id { get; set; }
    public string? DateFrom { get; set; }
    public string? DateTo { get; set; }
    public string? TableName { get; set; }
}
