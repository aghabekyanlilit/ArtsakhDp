using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;

namespace ArtsakhApp.Application.Conversations;

public interface IConversationService
{
    //Task<Guid> GetOrCreateConversationAsync(
    //    GetOrCreateConversationCommand command,
    //    CancellationToken cancellationToken);

    Task<List<ConversationResponse>> GetConversationsAsync(GetConversationQuery query, CancellationToken cancellationToken);

    Task<ChatMessageResponse> SendMessageAsync(SendMessageCommand command, CancellationToken cancellationToken);

    // Get all conversations for a user
    Task<PaginatedList<ConversationResponse>> GetUserConversationsAsync(
            GetUserConversationsQuery request,
            CancellationToken cancellationToken);
    // Get all messages for a conversation
    Task<PaginatedList<ChatMessageResponse>> GetMessagesAsync(GetMessagesQuery query, CancellationToken cancellationToken);

    // Mark conversation as read by user
    Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken);

    //// Optional: assign employee to conversation (support workflow)
    //Task AssignEmployeeAsync(AssignEmployeeCommand command, CancellationToken cancellationToken);
    //Task<bool> CanUserAccessConversationAsync(string userId, Guid conversationId);
    //Task SetSignalROnlineAsync(string userId, bool isOnline, CancellationToken cancellationToken);

    //Task<List<string>> GetParticipantUserIdsAsync(Guid conversationId);
    Task<PaginatedList<ChatMessageResponse>> GetAllSupportMessages(
       GetSupportMessagesQuery request,
       CancellationToken cancellationToken);
    Task<int> GetUnreadCountAsync(CancellationToken ct);
    Task<Guid?> GetUserSupportConversationIdAsync(CancellationToken cancellationToken);
}
