using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Audits;
using ArtsakhApp.Application.Audits.Models.Queries;
using ArtsakhApp.Application.Audits.Models.Responses;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
public class AuditsController(IAuditService auditService) : ApiControllerBase
{
    [HttpGet("log")]
    public async Task<ActionResult<PaginatedList<AuditResponse>>> GetAuditLog([FromQuery] GetAuditLogQuery query, CancellationToken cancellationToken)
    {
        var result = await auditService.GetAuditLogAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("table-names")]
    public async Task<ActionResult<List<string>>> GetAuditTableNames(CancellationToken cancellationToken)
    {
        var tableNames = await auditService.GetAuditTableNamesAsync(cancellationToken);
        return Ok(tableNames);
    }

    [HttpGet("download")]
    public async Task<IActionResult> DownloadAuditLog([FromQuery] DownloadAuditLogQuery query, CancellationToken cancellationToken)
    {
        var fileBytes = await auditService.DownloadAuditLogAsync(query, cancellationToken);

        if (fileBytes == null || fileBytes.Length == 0)
            return NotFound();

        var fileName = $"{query.TableName ?? "Audit"}_logs.zip";
        return File(fileBytes, "application/zip", fileName);
    }
}
