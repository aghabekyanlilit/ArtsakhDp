using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Commands;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.Conversations.Queries;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Route("api/conversations")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ConversationsController(
    IConversationCommandService commandService,
    IConversationQueryService queryService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<ConversationResponse>>> GetPaginated(
       [FromQuery] GetUserConversationsQuery query,
       CancellationToken cancellationToken)
    {
        var result = await queryService.GetUserConversationsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("with-user")]
    public async Task<ActionResult<List<ConversationResponse>>> GetConversationWithUser(
       [FromQuery] GetConversationQuery query,
       CancellationToken cancellationToken)
    {
        var conversationId = await queryService.GetConversationsAsync(query, cancellationToken);
        return Ok(conversationId);
    }

    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [HttpGet("support-conversation")]
    public async Task<IActionResult> GetSupportConversationId(
      CancellationToken cancellationToken)
    {
        var conversationId = await queryService.GetUserSupportConversationIdAsync(cancellationToken);
        return new JsonResult(conversationId) { StatusCode = StatusCodes.Status200OK };
    }

    [HttpPost("create-group")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer}")]
    public async Task<ActionResult<Guid>> CreateGroup(
        [FromForm] CreateGroupConversationCommand command, 
        CancellationToken cancellationToken)
    {
        var conversationId = await commandService.CreateGroupConversationAsync(command, cancellationToken);
        return Ok(conversationId);
    }

    [HttpPut("update-group")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer}")]
    public async Task<IActionResult> UpdateGroup(
        [FromForm] UpdateGroupConversationCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.UpdateGroupConversationAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("delete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer}")]
    public async Task<IActionResult> DeleteConversation(
        [FromBody] DeleteConversationCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.DeleteConversationAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("delete-group-photo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer}")]
    public async Task<IActionResult> DeleteGroupPhoto(
        [FromBody] DeleteGroupPhotoCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.DeleteGroupPhotoAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("employee/groups")]
    [ProducesResponseType(typeof(PaginatedList<EmployeeGroupConversationResponse>), StatusCodes.Status200OK)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Coordinator}")]
    public async Task<ActionResult<PaginatedList<EmployeeGroupConversationResponse>>> GetGroupsForEmployee(
        [FromQuery] GetGroupConversationsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await queryService.GetGroupConversationsForEmployeeAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost("block-group")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Coordinator}")]
    public async Task<IActionResult> BlockGroup(
        [FromBody] BlockGroupChatCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.BlockGroupChatAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("unblock-group")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Coordinator}")]
    public async Task<IActionResult> UnblockGroup(
        [FromBody] UnblockGroupChatCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.UnblockGroupChatAsync(command, cancellationToken);
        return NoContent();
    }
}
