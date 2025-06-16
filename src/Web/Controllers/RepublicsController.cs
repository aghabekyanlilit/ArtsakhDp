using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Republics;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Republics.Models.Commands;
using ArtsakhApp.Application.Republics.Models.Queries;
using ArtsakhApp.Application.Republics.Models.Responses;

namespace ArtsakhApp.Web.Controllers;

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
    public async Task<ActionResult<RepublicResponse>> GetById(
        Guid id, 
        [FromQuery] Language language, 
        CancellationToken cancellationToken)
    {
        var result = await republicService.GetByIdAsync(id, language, cancellationToken);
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

    [HttpPut("disable/{id:guid}")]
    public async Task<IActionResult> Disable(
        Guid id, 
        CancellationToken cancellationToken)
    {
        await republicService.DisableAsync(id, cancellationToken);
        return NoContent();
    }
}
