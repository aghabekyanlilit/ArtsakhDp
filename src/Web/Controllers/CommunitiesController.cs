using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Communities;
using ArtsakhApp.Application.Communities.Models.Commands;
using ArtsakhApp.Application.Communities.Models.Queries;
using ArtsakhApp.Application.Communities.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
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
    public async Task<ActionResult<CommunityDetailResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var community = await communityService.GetByIdAsync(id, cancellationToken);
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

    [HttpGet("by-province")]
    public async Task<ActionResult<List<CommunityResponse>>> GetByProvince(
        [FromQuery] GetCommunitiesByProvinceIdQuery query,
        CancellationToken cancellationToken)
    {
        var communities = await communityService.GetByProvinceIdAsync(query, cancellationToken);
        return Ok(communities);
    }

    [HttpGet("by-type")]
    public async Task<ActionResult<List<CommunityResponse>>> GetByType(
        [FromQuery] GetCommunitiesByCommunityTypeQuery query, CancellationToken cancellationToken)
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

    [HttpPut("change-status/{id:guid}")]
    public async Task<IActionResult> ChangeStatus(Guid id, CancellationToken cancellationToken)
    {
        await communityService.ChangeStatusAsync(id, cancellationToken);
        return NoContent();
    }
}
