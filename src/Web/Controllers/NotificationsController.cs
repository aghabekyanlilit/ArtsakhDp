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
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class NotificationsController(
    INotificationCreator notificationCreator,
    INotificationManager notificationManager,
    INotificationReader notificationReader,
    IUserNotificationService userNotificationService,
    ITechnicalNotificationService technicalNotificationService) : ApiControllerBase
{
    [HttpPost("by-query")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<Guid>> CreateByFilter([FromBody] CreateNotificationByFilterCommand request,
        CancellationToken cancellationToken)
    {
        var id = await notificationCreator.CreateByFilterAsync(request, cancellationToken);
        return Ok(id);
    }
    
    [HttpPost("by-users")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<Guid>> CreateByUsers([FromBody] CreateNotificationByUsersCommand request,
        CancellationToken cancellationToken)
    {
        var id = await notificationCreator.CreateByUsersAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await notificationManager.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
    
    [HttpPut("{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateNotificationCommand request, CancellationToken cancellationToken)
    {
        await notificationManager.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<NotificationResponse>> GetById(Guid id, [FromQuery] Language language, CancellationToken cancellationToken)
    {
        var result = await notificationReader.GetByIdAsync(id, language, cancellationToken);
        return Ok(result);
    }

    [HttpGet("paginated")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<PaginatedList<NotificationResponse>>> GetPaginated(
        [FromQuery] GetPaginatedNotificationQuery query,
        CancellationToken cancellationToken)
    {
        var result = await notificationReader.GetPaginatedAsync(query, cancellationToken);
        return Ok(result);
    }
    
    [HttpGet("{id:guid}/people/paginated")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<PaginatedList<PersonForNotificationResponse>>> GetPeoplePaginated(
        Guid id,
        [FromQuery] GetNotificationPeopleRequest query,
        CancellationToken cancellationToken)
    {
        query.NotificationId = id;
        var result = await notificationReader.GetPeoplePaginatedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost("create-for-user")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<Guid>> CreateForUser(
        [FromBody] CreateNotificationForUserCommand command,
        CancellationToken cancellationToken)
    {
        var id = await notificationCreator.CreateForUserAsync(command, cancellationToken);

        return Ok(new { Id = id });
    }

    [HttpPost("technical")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<Guid>> CreateTechnical(
        [FromBody] CreateTechnicalNotificationCommand request,
        CancellationToken cancellationToken)
    {
        var id = await notificationCreator.CreateTechnicalAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpDelete("technical/{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<IActionResult> DeleteTechnical(Guid id, CancellationToken cancellationToken)
    {
        await notificationManager.DeleteTechnicalAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPut("technical/{id:guid}")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<IActionResult> UpdateTechnical(Guid id, [FromBody] UpdateTechnicalNotificationCommand request, CancellationToken cancellationToken)
    {
        await notificationManager.UpdateTechnicalAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<UserNotificationResponse>>> GetUserNotifications(
       [FromQuery] GetUserNotificationsQuery query,
       CancellationToken cancellationToken)
    {
        var result = await userNotificationService.GetUserNotificationsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("active-technical")]
    public async Task<ActionResult<List<TechnicalNotificationResponse>>> GetActiveTechnicalNotifications(
        [FromQuery] GetActiveTechnicalNotificationsQuery query,
        CancellationToken cancellationToken)
    {
        var notifications = await technicalNotificationService.GetActiveTechnicalNotificationsAsync(query, cancellationToken);
        return Ok(notifications);
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
    {
        var count = await userNotificationService.GetUnreadNotificationsCountAsync(cancellationToken);
        return Ok(count);
    }

    [HttpGet("technical")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<PaginatedList<TechnicalNotificationResponse>>> GetTechnicalNotifications(
        [FromQuery] GetTechnicalNotificationsQuery query,
        CancellationToken cancellationToken)
    {
        var notifications = await technicalNotificationService
            .GetPaginatedTechnicalNotificationsAsync(query, cancellationToken);

        return Ok(notifications);
    }

    [HttpGet("personal")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<PaginatedList<PersonalNotificationResponse>>> GetPersonalNotifications(
        [FromQuery] GetUserNotificationsForUserQuery query,
        CancellationToken cancellationToken)
    {
        var notifications = await userNotificationService.GetPersonalNotificationsForUserAsync(query, cancellationToken);

        return Ok(notifications);
    }

    [HttpPost("{id:guid}/mark-as-read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var command = new MarkAsReadCommand
        {
            NotificationId = id
        };

        await userNotificationService.MarkAsReadAsync(command, cancellationToken);

        return NoContent();
    }

    [HttpPost("mark-all-as-read")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await userNotificationService.MarkAllAsReadAsync(cancellationToken);

        return NoContent();
    }
}
