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
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer}")]
public class ConversationParticipantsController(
    IConversationCommandService commandService,
    IConversationQueryService queryService) : ApiControllerBase
{
    [HttpGet("group-participants")]
    [ProducesResponseType(typeof(PaginatedList<GroupParticipantResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedList<GroupParticipantResponse>>> GetGroupParticipants(
        [FromQuery] GetGroupParticipantsQuery query,
        CancellationToken cancellationToken)
    {
        var participants = await queryService.GetGroupParticipantsAsync(query, cancellationToken);
        return Ok(participants);
    }

    [HttpPost("add-participants")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddParticipants(
        [FromBody] AddGroupParticipantsCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.AddParticipantsToGroupAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("remove-participant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RemoveParticipant(
        [FromBody] RemoveGroupParticipantCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.RemoveGroupParticipantAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("leave-group")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LeaveGroup(
        [FromBody] LeaveGroupConversationCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.LeaveGroupConversationAsync(command, cancellationToken);
        return NoContent();
    }
}
