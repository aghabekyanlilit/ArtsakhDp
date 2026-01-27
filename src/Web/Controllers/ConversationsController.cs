using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.Lands;
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Domain._Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace ArtsakhApp.Web.Controllers;

[Authorize]
public class ConversationsController(IConversationService conversationService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<ConversationResponse>>> GetPaginated(
       [FromQuery] GetUserConversationsQuery query,
       CancellationToken cancellationToken)
    {
        var result = await conversationService.GetUserConversationsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{conversationId}/messages")]
    public async Task<IActionResult> GetMessages(Guid conversationId, [FromQuery] GetMessagesQuery query, CancellationToken ct)
    {
        query.ConversationId = conversationId;
        var messages = await conversationService.GetMessagesAsync(query, ct);
        return Ok(messages);
    }

    [HttpPost("get-or-create")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetOrCreate([FromBody] GetOrCreateConversationCommand command, CancellationToken ct)
    {
        var conversationId = await conversationService.GetOrCreateConversationAsync(command, ct);
        return Ok(conversationId);
    }

    //[HttpGet("with/{userId}")]
    //public async Task<ActionResult<ConversationResponse>> GetConversationWithUser(
    //   string userId,
    //   CancellationToken cancellationToken)
    //{
    //    var conversationId = await conversationService.GetConversationAsync(userId, cancellationToken);
    //    return Ok(conversationId);
    //}

    [HttpPost]
    [ProducesResponseType(typeof(ChatMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ChatMessageResponse>> Create(
       [FromBody] SendMessageCommand request,
       CancellationToken cancellationToken)
    {
        var response = await conversationService.SendMessageAsync(request, cancellationToken);

        return Ok(response);
    }
}
