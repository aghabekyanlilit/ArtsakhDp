using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Provinces.Models;
using ArtsakhApp.Application.Provinces.Responses;
using ArtsakhApp.Web.Controllers.Base;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class ProvincesController : ApiBaseController
{
    private readonly IProvinceService _provinceService;

    public ProvincesController(IProvinceService provinceService)
    {
        _provinceService = provinceService;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateProvinceRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _provinceService.CreateAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProvinceResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var province = await _provinceService.GetByIdAsync(id, cancellationToken);
        if (province == null)
            return NotFound();

        return Ok(province);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<ProvinceResponse>>> GetPaginated(
        [FromQuery] PaginatedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _provinceService.GetAllPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("active-paginated")]
    public async Task<ActionResult<PaginatedList<ProvinceResponse>>> GetActivePaginated(
        [FromQuery] PaginatedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _provinceService.GetActivePaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("by-republic/{republicId:guid}")]
    public async Task<ActionResult<List<ProvinceResponse>>> GetByRepublicId(Guid republicId, CancellationToken cancellationToken)
    {
        var provinces = await _provinceService.GetByRepublicIdAsync(republicId, cancellationToken);
        return Ok(provinces);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateProvinceRequest request,
        CancellationToken cancellationToken)
    {
        await _provinceService.UpdateAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("disable/{id:guid}")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        await _provinceService.DisableAsync(id, cancellationToken);
        return NoContent();
    }
}
