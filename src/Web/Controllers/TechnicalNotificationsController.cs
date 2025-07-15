using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Republics.Models.Responses;
using ArtsakhApp.Application.TechnicalNotifications.Interfaces;
using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class TechnicalNotificationsController(ITechnicalNotificationService technicalNotificationService)
    : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromBody] CreateTechnicalNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var id = await technicalNotificationService.CreateAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await technicalNotificationService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RepublicResponse>> GetById(
        Guid id,
        [FromQuery] Language language,
        CancellationToken cancellationToken)
    {
        var result = await technicalNotificationService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpGet("paginated")]
    public async Task<ActionResult<PaginatedList<RepublicResponse>>> GetPaginated(
        [FromQuery] GetPaginatedTechnicalNotificationRequest query,
        CancellationToken cancellationToken)
    {
        var result = await technicalNotificationService.GetPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }
}
