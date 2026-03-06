using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CoOwners;
using ArtsakhApp.Application.CoOwners.Models.Commands.Create;
using ArtsakhApp.Application.CoOwners.Models.Commands.Update;
using ArtsakhApp.Application.CoOwners.Models.Queries;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class CoOwnersController(ICoOwnerService coOwnerService) : ApiControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CoOwnerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CoOwnerResponse>> CreateCoOwner(
        [FromBody] CreateCoOwnerCommand request, 
        CancellationToken cancellationToken)
    {
        var result = await coOwnerService.CreateCoOwnerAsync(request, cancellationToken);

        return Ok(result);
    }

    [HttpPut]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateCoOwner(
        [FromBody] UpdateCoOwnerCommand request, 
        CancellationToken cancellationToken)
    {
        await coOwnerService.UpdateCoOwnerAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpGet("by-social-card")]
    public async Task<Result<CoOwnerResponse?>> GetCoOwnerBySocialCard(
        [FromQuery] GetCoOwnerBySocialCardQuery request, 
        CancellationToken cancellationToken)
    {
        var result = await coOwnerService.GetCoOwnerBySocialCardAsync(request, cancellationToken);
        return result;
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpGet]
    public async Task<ActionResult<PaginatedList<CoOwnerResponse>>> GetCoOwners(
       [FromQuery] GetCoOwnersQuery query,
       CancellationToken cancellationToken)
    {
        var result = await coOwnerService.GetCoOwnersAsync(query, cancellationToken);
        return Ok(result);
    }
}
