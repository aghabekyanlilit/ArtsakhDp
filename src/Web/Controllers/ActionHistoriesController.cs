using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.ActionHistories.Models.Queries;
using ArtsakhApp.Application.ActionHistories.Models.Responses;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
public class ActionHistoriesController(IActionHistoryService actionHistoryService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<ActionHistoryResponse>>> GetPaginated(
       [FromQuery] GetActionHistoriesQuery query,
       CancellationToken cancellationToken)
    {
        var result = await actionHistoryService.GetPaginatedAsync(query, cancellationToken);

        return Ok(result);
    }
}
