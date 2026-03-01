using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ConversationsController(IConversationService conversationService) : ApiControllerBase
{
    [HttpGet]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    public async Task<ActionResult<PaginatedList<ConversationResponse>>> GetPaginated(
       [FromQuery] GetUserConversationsQuery query,
       CancellationToken cancellationToken)
    {
        var result = await conversationService.GetUserConversationsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("messages")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    public async Task<ActionResult<PaginatedList<ChatMessageResponse>>> GetMessages(
        [FromQuery] GetMessagesQuery query, 
        CancellationToken cancellationToken)
    {
        var messages = await conversationService.GetMessagesAsync(query, cancellationToken);
        return Ok(messages);
    }

    [HttpGet("with-user")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    public async Task<ActionResult<List<ConversationResponse>>> GetConversationWithUser(
       [FromQuery] GetConversationQuery query,
       CancellationToken cancellationToken)
    {
        var conversationId = await conversationService.GetConversationsAsync(query, cancellationToken);
        return Ok(conversationId);
    }

    [HttpPost("send-message")]
    [ProducesResponseType(typeof(ChatMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ChatMessageResponse>> SendMessage(
       [FromBody] SendMessageCommand request,
       CancellationToken cancellationToken)
    {
        var response = await conversationService.SendMessageAsync(request, cancellationToken);

        return Ok(response);
    }

    [HttpPost("mark-as-read")]
    public async Task<IActionResult> MarkAsRead(
        [FromBody] MarkAsReadCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.MarkAsReadAsync(command, cancellationToken);

        return NoContent();
    }

    [HttpGet("support-messages")]
    public async Task<ActionResult<PaginatedList<ChatMessageResponse>>> GetAllSupportMessages(
       [FromQuery] GetSupportMessagesQuery request,
       CancellationToken cancellationToken)
    {
        var paginatedMessages = await conversationService
            .GetAllSupportMessages(request, cancellationToken);

        return Ok(paginatedMessages);
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
    {
        var count = await conversationService.GetUnreadCountAsync(cancellationToken);
        return Ok(count);
    }

    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [HttpGet("support-conversation")]
    public async Task<IActionResult> GetSupportConversationId(
      CancellationToken cancellationToken)
    {
        var conversationId =
            await conversationService.GetUserSupportConversationIdAsync(cancellationToken);

        return new JsonResult(conversationId)
        {
            StatusCode = StatusCodes.Status200OK
        };
    }

    [HttpPost("create-group")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> CreateGroup(
        [FromForm] CreateGroupConversationCommand command, 
        CancellationToken cancellationToken)
    {
        var conversationId = await conversationService.CreateGroupConversationAsync(command, cancellationToken);

        return Ok(conversationId);
    }

    [HttpPost("add-participants")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddParticipants(
        [FromBody] AddGroupParticipantsCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.AddParticipantsToGroupAsync(command, cancellationToken);

        return NoContent();
    }

    [HttpGet("group-participants")]
    [ProducesResponseType(typeof(List<GroupParticipantResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GroupParticipantResponse>>> GetGroupParticipants(
        [FromQuery] GetGroupParticipantsQuery query,
        CancellationToken cancellationToken)
    {
        var participants = await conversationService.GetGroupParticipantsAsync(query, cancellationToken);
        return Ok(participants);
    }

    [HttpGet("search-people")]
    [ProducesResponseType(typeof(PaginatedList<GroupParticipantResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedList<GroupParticipantResponse>>> SearchPeople(
        [FromQuery] SearchPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var people = await conversationService.SearchPeopleAsync(query, cancellationToken);
        return Ok(people);
    }

    [HttpPut("update-group")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateGroup(
        [FromForm] UpdateGroupConversationCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.UpdateGroupConversationAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("remove-participant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RemoveParticipant(
        [FromBody] RemoveGroupParticipantCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.RemoveGroupParticipantAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("leave-group")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LeaveGroup(
        [FromBody] LeaveGroupConversationCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.LeaveGroupConversationAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("block")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> BlockUser(
        [FromBody] BlockUserCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.BlockUserAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("unblock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UnblockUser(
        [FromBody] UnblockUserCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.UnblockUserAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("delete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteConversation(
        [FromBody] DeleteConversationCommand command,
        CancellationToken cancellationToken)
    {
        await conversationService.DeleteConversationAsync(command, cancellationToken);
        return NoContent();
    }
}
