using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Communities;
using ArtsakhApp.Application.Communities.Models.Commands;
using ArtsakhApp.Application.Communities.Models.Queries;
using ArtsakhApp.Application.Communities.Models.Responses;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class CommunitiesController(ICommunityService communityService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateCommunityCommand request, 
        CancellationToken cancellationToken)
    {
        var id = await communityService.CreateAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CommunityResponse>> GetById(
        Guid id,
        [FromQuery] Language language, 
        CancellationToken cancellationToken)
    {
        var community = await communityService.GetByIdAsync(id, language, cancellationToken);
        if (community == null)
            return NotFound();
        return Ok(community);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<CommunityResponse>>> GetPaginated(
        [FromQuery] GetPaginatedCommunitiesQuery query, 
        CancellationToken cancellationToken)
    {
        var result = await communityService.GetAllPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("active-paginated")]
    public async Task<ActionResult<PaginatedList<CommunityResponse>>> GetActivePaginated(
        [FromQuery] GetPaginatedCommunitiesQuery query, 
        CancellationToken cancellationToken)
    {
        var result = await communityService.GetActivePaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("by-province/{provinceId:guid}")]
    public async Task<ActionResult<List<CommunityResponse>>> GetByProvince(
        GetCommunitiesByProvinceIdQuery query,
        CancellationToken cancellationToken)
    {
        var communities = await communityService.GetByProvinceIdAsync(query, cancellationToken);
        return Ok(communities);
    }

    [HttpGet("by-type/{communityType}")]
    public async Task<ActionResult<List<CommunityResponse>>> GetByType(
        GetCommunitiesByCommunityTypeQuery query, CancellationToken cancellationToken)
    {
        var communities = await communityService.GetByCommunityTypeAsync(query, cancellationToken);
        return Ok(communities);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateCommunityCommand request, 
        CancellationToken cancellationToken)
    {
        await communityService.UpdateAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("disable/{id:guid}")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await communityService.DisableAsync(id, cancellationToken);
        return NoContent();
    }
}
