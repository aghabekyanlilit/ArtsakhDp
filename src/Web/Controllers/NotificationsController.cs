using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

[Authorize(Policy = Policies.EmployeeOnly)]
public class NotificationsController(INotificationService notificationService)
    : ApiControllerBase
{
    [HttpPost("by-query")]
    public async Task<ActionResult<Guid>> CreateByFilter([FromBody] CreateNotificationByFilterCommand request,
        CancellationToken cancellationToken)
    {
        var id = await notificationService.CreateByFilterAsync(request, cancellationToken);
        return Ok(id);
    }
    
    [HttpPost("by-users")]
    public async Task<ActionResult<Guid>> CreateByUsers([FromBody] CreateNotificationByUsersCommand request,
        CancellationToken cancellationToken)
    {
        var id = await notificationService.CreateByUsersAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await notificationService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
    
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateNotificationCommand request, CancellationToken cancellationToken)
    {
        await notificationService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<NotificationResponse>> GetById(Guid id, [FromQuery] Language language, CancellationToken cancellationToken)
    {
        var result = await notificationService.GetByIdAsync(id, language, cancellationToken);
        return Ok(result);
    }

    [HttpGet("paginated")]
    public async Task<ActionResult<PaginatedList<NotificationResponse>>> GetPaginated(
        [FromQuery] GetPaginatedNotificationQuery query,
        CancellationToken cancellationToken)
    {
        var result = await notificationService.GetPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }
    
    [HttpGet("{id:guid}/people/paginated")]
    public async Task<ActionResult<PaginatedList<PersonForNotificationResponse>>> GetPeoplePaginated(
        Guid id,
        [FromQuery] GetNotificationPeopleRequest query,
        CancellationToken cancellationToken)
    {
        query.NotificationId = id;
        var result = await notificationService.GetPeoplePaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost("create-for-user")]
    public async Task<ActionResult<Guid>> CreateForUser(
        [FromBody] CreateNotificationForUserCommand command,
        CancellationToken cancellationToken)
    {
        var id = await notificationService.CreateForUserAsync(command, cancellationToken);

        return Ok(new { Id = id });
    }

    [HttpPost("technical")]
    public async Task<ActionResult<Guid>> CreateTechnical(
        [FromBody] CreateTechnicalNotificationCommand request,
        CancellationToken cancellationToken)
    {
        var id = await notificationService.CreateTechnicalAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<UserNotificationResponse>>> GetUserNotifications(
       [FromQuery] GetUserNotificationsQuery query,
       CancellationToken cancellationToken)
    {
        var result = await notificationService.GetUserNotificationsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("last-technical")]
    public async Task<ActionResult<List<TechnicalNotificationResponse>>> GetLastTechnicalNotifications(CancellationToken cancellationToken)
    {
        var notifications = await notificationService.GetLastTechnicalNotificationsAsync(cancellationToken);
        return Ok(notifications);
    }
}
