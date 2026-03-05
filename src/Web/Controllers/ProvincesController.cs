using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Provinces.Models.Commands;
using ArtsakhApp.Application.Provinces.Models.Queries;
using ArtsakhApp.Application.Provinces.Models.Responses;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ProvincesController(IProvinceService provinceService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateProvinceCommand request,
        CancellationToken cancellationToken)
    {
        var id = await provinceService.CreateAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProvinceDetailResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var province = await provinceService.GetByIdAsync(id, cancellationToken);
        if (province == null)
            return NotFound();

        return Ok(province);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<ProvinceResponse>>> GetPaginated(
        [FromQuery] GetPaginatedProvincesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await provinceService.GetAllPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("active-paginated")]
    public async Task<ActionResult<PaginatedList<ProvinceResponse>>> GetActivePaginated(
        [FromQuery] GetPaginatedProvincesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await provinceService.GetActivePaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("by-republic")]
    public async Task<ActionResult<List<ProvinceResponse>>> GetByRepublicId(
        [FromQuery] GetProvincesByRepublicIdQuery query, 
        CancellationToken cancellationToken)
    {
        var provinces = await provinceService.GetByRepublicIdAsync(query, cancellationToken);
        return Ok(provinces);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateProvinceCommand request,
        CancellationToken cancellationToken)
    {
        await provinceService.UpdateAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("change-status/{id:guid}")]
    public async Task<IActionResult> ChangeStatus(Guid id, CancellationToken cancellationToken)
    {
        await provinceService.ChangeStatusAsync(id, cancellationToken);
        return NoContent();
    }
}
