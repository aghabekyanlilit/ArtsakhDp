using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PersonMergeHistories;
using ArtsakhApp.Application.PersonMergeHistories.Models.Queries;
using ArtsakhApp.Application.PersonMergeHistories.Models.Responses;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class PersonMergeHistoriesController(IPersonMergeHistoryService personMergeHistoryService) : ApiControllerBase
{
    [Authorize(Policy = Policies.EmployeeOnly)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedList<PersonMergeHistoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedList<PersonMergeHistoryResponse>>> GetPaginated(
       [FromQuery] GetPersonMergeHistoriesQuery query,
       CancellationToken cancellationToken)
    {
        var result = await personMergeHistoryService.GetPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }
}
