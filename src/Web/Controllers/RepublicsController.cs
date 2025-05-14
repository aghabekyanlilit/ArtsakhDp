using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Republics.Models;
using ArtsakhApp.Application.Republics.Responses;
using ArtsakhApp.Application.Republics;
using ArtsakhApp.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class RepublicsController(IRepublicService republicService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromBody] CreateRepublicRequest request, CancellationToken cancellationToken)
    {
        var id = await republicService.CreateAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateRepublicRequest request, CancellationToken cancellationToken)
    {
        await republicService.UpdateAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RepublicResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await republicService.GetByIdAsync(id, cancellationToken);
        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet("paginated")]
    public async Task<ActionResult<PaginatedList<RepublicResponse>>> GetPaginated([FromQuery] PaginatedQuery query, CancellationToken cancellationToken)
    {
        var result = await republicService.GetAllPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("active-paginated")]
    public async Task<ActionResult<PaginatedList<RepublicResponse>>> GetPaginatedActive([FromQuery] PaginatedQuery query, CancellationToken cancellationToken)
    {
        var result = await republicService.GetActivePaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPut("disable/{id:guid}")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await republicService.DisableAsync(id, cancellationToken);
        return NoContent();
    }
}
