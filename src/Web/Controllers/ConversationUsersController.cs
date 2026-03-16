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
public class ConversationUsersController(
    IConversationCommandService commandService,
    IConversationQueryService queryService) : ApiControllerBase
{
    [HttpGet("search-people")]
    [ProducesResponseType(typeof(PaginatedList<GroupParticipantResponse>), StatusCodes.Status200OK)]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer}")]
    public async Task<ActionResult<PaginatedList<GroupParticipantResponse>>> SearchPeople(
        [FromQuery] SearchPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var people = await queryService.SearchPeopleAsync(query, cancellationToken);
        return Ok(people);
    }

    [HttpPost("block")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> BlockUser(
        [FromBody] BlockUserCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.BlockUserAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("unblock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UnblockUser(
        [FromBody] UnblockUserCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.UnblockUserAsync(command, cancellationToken);
        return NoContent();
    }
}
