using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.Conversations.Commands;
using ArtsakhApp.Application.Conversations.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Route("api/conversations")]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ConversationMessagesController(
    IConversationCommandService commandService,
    IConversationQueryService queryService) : ApiControllerBase
{
    [HttpGet("messages")]
    public async Task<ActionResult<PaginatedList<ChatMessageResponse>>> GetMessages(
        [FromQuery] GetMessagesQuery query, 
        CancellationToken cancellationToken)
    {
        var messages = await queryService.GetMessagesAsync(query, cancellationToken);
        return Ok(messages);
    }

    [HttpGet("support-messages")]
    public async Task<ActionResult<PaginatedList<ChatMessageResponse>>> GetAllSupportMessages(
       [FromQuery] GetSupportMessagesQuery request,
       CancellationToken cancellationToken)
    {
        var paginatedMessages = await queryService.GetAllSupportMessages(request, cancellationToken);
        return Ok(paginatedMessages);
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
    {
        var count = await queryService.GetUnreadCountAsync(cancellationToken);
        return Ok(count);
    }

    [HttpPost("send-message")]
    [ProducesResponseType(typeof(ChatMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ChatMessageResponse>> SendMessage(
       [FromBody] SendMessageCommand request,
       CancellationToken cancellationToken)
    {
        var response = await commandService.SendMessageAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("mark-as-read")]
    public async Task<IActionResult> MarkAsRead(
        [FromBody] MarkAsReadCommand command,
        CancellationToken cancellationToken)
    {
        await commandService.MarkAsReadAsync(command, cancellationToken);
        return NoContent();
    }
}
