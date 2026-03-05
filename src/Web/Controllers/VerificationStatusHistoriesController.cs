using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Application.VerificationStatusHistories.Models.Queries;
using ArtsakhApp.Application.VerificationStatusHistories.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class VerificationStatusHistoriesController(IVerificationStatusHistoryService verificationStatusHistoryService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<VerificationStatusHistoryResponse>>> GetHistoryByEntityId(
        [FromQuery] GetVerificationStatusHistoryByEntityIdQuery query,
        CancellationToken cancellationToken)
    {
        var result = await verificationStatusHistoryService.GetHistoryByEntityIdAsync(query, cancellationToken);
        return Ok(result);
    }
}
