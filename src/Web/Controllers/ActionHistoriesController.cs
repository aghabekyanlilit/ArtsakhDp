using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.ActionHistories.Models.Queries;
using ArtsakhApp.Application.ActionHistories.Models.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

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
