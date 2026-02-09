using System.IO.Compression;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Audits.Models.Queries;
using ArtsakhApp.Application.Audits.Models.Responses;
using ArtsakhApp.Application.DbContexts;
using Newtonsoft.Json;

namespace ArtsakhApp.Application.Audits;
public class AuditService(IApplicationDbContext context) : IAuditService
{
    public async Task<PaginatedList<AuditResponse>> GetAuditLogAsync(GetAuditLogQuery request, CancellationToken cancellationToken)
    {
        var audits = context.Audits.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Id))
        {
            if (!Guid.TryParse(request.Id, out var id))
            {
                audits = audits.Where(_ => false);
            }
            else
            {
                audits = audits.Where(x => x.Id == id);
            }
        }

        if (!string.IsNullOrEmpty(request.TableName))
            audits = audits.Where(x => x.TableName.ToLower().Contains(request.TableName.ToLower()));

        if (!string.IsNullOrWhiteSpace(request.DateFrom))
        {
            var applyDateFrom = DateTimeOffset.Parse(request.DateFrom);
            audits = audits.Where(l => l.LoggedAt.Date >= applyDateFrom.Date);
        }

        if (!string.IsNullOrWhiteSpace(request.DateTo))
        {
            var applyDateTo = DateTimeOffset.Parse(request.DateTo);
            audits = audits.Where(l => l.LoggedAt.Date <= applyDateTo.Date);
        }

        return await audits
            .OrderByDescending(x => x.LoggedAt)
            .Select(x => new AuditResponse
            {
                Id = x.Id,
                TableName = x.TableName,
                LoggedAt = x.LoggedAt,
                KeyValues = x.KeyValues,
                OldValues = x.OldValues,
                NewValues = x.NewValues,
            })
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }

    public async Task<List<string>> GetAuditTableNamesAsync(CancellationToken cancellationToken)
    {
        return await context.Audits
            .AsNoTracking()
            .Select(a => a.TableName)
            .Where(name => !string.IsNullOrEmpty(name))
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);
    }

    public async Task<byte[]> DownloadAuditLogAsync(DownloadAuditLogQuery request, CancellationToken cancellationToken)
    {
        var auditsQuery = context.Audits.AsNoTracking();

        if (!string.IsNullOrEmpty(request.TableName))
            auditsQuery = auditsQuery.Where(x => x.TableName.ToLower().Contains(request.TableName.ToLower()));

        if (!string.IsNullOrWhiteSpace(request.DateFrom))
        {
            var applyDateFrom = DateTimeOffset.Parse(request.DateFrom).UtcDateTime;
            auditsQuery = auditsQuery.Where(l => l.LoggedAt >= applyDateFrom);
        }

        if (!string.IsNullOrWhiteSpace(request.DateTo))
        {
            var applyDateTo = DateTimeOffset.Parse(request.DateTo).UtcDateTime;
            auditsQuery = auditsQuery.Where(l => l.LoggedAt <= applyDateTo);
        }

        var audits = await auditsQuery.ToListAsync(cancellationToken);

        if (!audits.Any())
            return Array.Empty<byte>();

        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            int index = 1;
            foreach (var audit in audits)
            {
                var auditData = new
                {
                    audit.Id,
                    audit.TableName,
                    audit.LoggedAt,
                    Date = audit.LoggedAt.AddHours(4),
                    KeyValues = audit.GetKeyValues(),
                    OldValues = audit.GetOldValues(),
                    NewValues = audit.GetNewValues()
                };

                var json = JsonConvert.SerializeObject(auditData, Formatting.Indented);
                var entry = archive.CreateEntry($"{request.TableName ?? "Audit"}_log_{index}.json", CompressionLevel.Optimal);
                using var entryStream = entry.Open();
                using var writer = new StreamWriter(entryStream);
                writer.Write(json);
                index++;
            }
        }

        return zipStream.ToArray();
    }
}
