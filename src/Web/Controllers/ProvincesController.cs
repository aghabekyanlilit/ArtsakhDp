using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Provinces.Models.Commands;
using ArtsakhApp.Application.Provinces.Models.Queries;
using ArtsakhApp.Application.Provinces.Models.Responses;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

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
    public async Task<ActionResult<ProvinceResponse>> GetById(
        Guid id,
        [FromQuery] Language language,
        CancellationToken cancellationToken)
    {
        var province = await provinceService.GetByIdAsync(id, language, cancellationToken);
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

    [HttpGet("by-republic/{republicId:guid}")]
    public async Task<ActionResult<List<ProvinceResponse>>> GetByRepublicId(
        GetProvincesByRepublicIdQuery query, 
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

    [HttpPut("disable/{id:guid}")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await provinceService.DisableAsync(id, cancellationToken);
        return NoContent();
    }
}
