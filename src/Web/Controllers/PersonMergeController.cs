using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PersonMerge;
using ArtsakhApp.Application.PersonMerge.Models.Commands;
using ArtsakhApp.Application.PersonMerge.Models.Queries;
using ArtsakhApp.Application.PersonMerge.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

public class PersonMergeController(IPersonMergeService personMergeService) : ApiControllerBase
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpPost("merge")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> MergePeople(
       [FromBody] MergePeopleCommand request,
       CancellationToken cancellationToken)
    {
        var mergedPersonId = await personMergeService.MergePeopleAsync(request, cancellationToken: cancellationToken);
        return Ok(mergedPersonId);
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedList<PersonMergeHistoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedList<PersonMergeHistoryResponse>>> GetPaginated(
       [FromQuery] GetPersonMergeHistoriesQuery query,
       CancellationToken cancellationToken)
    {
        var result = await personMergeService.GetPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }
}
