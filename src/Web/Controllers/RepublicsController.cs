using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Republics;
using ArtsakhApp.Application.Republics.Models.Commands;
using ArtsakhApp.Application.Republics.Models.Queries;
using ArtsakhApp.Application.Republics.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class RepublicsController(IRepublicService republicService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateRepublicCommand request, 
        CancellationToken cancellationToken)
    {
        var id = await republicService.CreateAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateRepublicCommand request, 
        CancellationToken cancellationToken)
    {
        await republicService.UpdateAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RepublicDetailResponse>> GetById(
        Guid id, 
        CancellationToken cancellationToken)
    {
        var result = await republicService.GetByIdAsync(id, cancellationToken);
        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet("paginated")]
    public async Task<ActionResult<PaginatedList<RepublicResponse>>> GetPaginated(
        [FromQuery] GetPaginatedRepublicsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await republicService.GetAllPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("active-paginated")]
    public async Task<ActionResult<PaginatedList<RepublicResponse>>> GetPaginatedActive(
        [FromQuery] GetPaginatedRepublicsQuery query, 
        CancellationToken cancellationToken)
    {
        var result = await republicService.GetActivePaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPut("change-status/{id:guid}")]
    public async Task<IActionResult> ChangeStatus(
        Guid id, 
        CancellationToken cancellationToken)
    {
        await republicService.ChangeStatusAsync(id, cancellationToken);
        return NoContent();
    }
}
