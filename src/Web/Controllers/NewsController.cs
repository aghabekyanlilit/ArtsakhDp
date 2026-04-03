using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Application.News;
using ArtsakhApp.Application.News.Models.Commands;
using ArtsakhApp.Application.News.Models.Queries;
using ArtsakhApp.Application.News.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class NewsController(INewsService newsService) : ApiControllerBase
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateNewsCommand request,
        CancellationToken cancellationToken)
    {
        var id = await newsService.CreateAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpPut]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateNewsCommand request,
        CancellationToken cancellationToken)
    {
        await newsService.UpdateAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<NewsDetailResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var building = await newsService.GetByIdAsync(id, cancellationToken);
        if (building == null)
            return NotFound();

        return Ok(building);
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpGet]
    public async Task<ActionResult<PaginatedList<NewsResponse>>> GetPaginated(
        [FromQuery] GetPaginatedNewsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await newsService.GetPaginatedAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await newsService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/state")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<IActionResult> ChangeState(Guid id, [FromQuery] NewsState state, CancellationToken cancellationToken)
    {
        await newsService.ChangeStateAsync(id, state, cancellationToken);
        return NoContent();
    }

    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<ActionResult<PaginatedList<NewsListByLanguageResponse>>> GetPaginatedByLanguage(
        [FromQuery] GetPaginatedNewsByLanguageQuery request,
        CancellationToken cancellationToken)
    {
        var result = await newsService.GetPaginatedByLanguageAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpGet("public/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<NewsPublicDetailResponse>> GetByIdAndLanguage(
        Guid id,
        [FromQuery] Language language,
        CancellationToken cancellationToken)
    {
        var result = await newsService.GetByIdAndLanguageAsync(id, language, cancellationToken);
        if (result == null)
            return NotFound();

        return Ok(result);
    }
}
