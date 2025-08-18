using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Audits.Models.Queries;
using ArtsakhApp.Application.Audits.Models.Responses;

namespace ArtsakhApp.Application.Audits;
public interface IAuditService
{
    Task<PaginatedList<AuditResponse>> GetAuditLogAsync(GetAuditLogQuery request, CancellationToken cancellationToken);
    Task<List<string>> GetAuditTableNamesAsync(CancellationToken cancellationToken);
    Task<byte[]> DownloadAuditLogAsync(DownloadAuditLogQuery request, CancellationToken cancellationToken);
}
