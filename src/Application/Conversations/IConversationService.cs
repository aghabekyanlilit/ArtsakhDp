using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;

namespace ArtsakhApp.Application.Conversations;

public interface IConversationService
{
    Task<List<ConversationResponse>> GetConversationsAsync(GetConversationQuery query, CancellationToken cancellationToken);

    Task<ChatMessageResponse> SendMessageAsync(SendMessageCommand command, CancellationToken cancellationToken);
    Task<PaginatedList<ConversationResponse>> GetUserConversationsAsync(
            GetUserConversationsQuery request,
            CancellationToken cancellationToken);
    Task<PaginatedList<ChatMessageResponse>> GetMessagesAsync(GetMessagesQuery query, CancellationToken cancellationToken);
    Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken);
    Task<PaginatedList<ChatMessageResponse>> GetAllSupportMessages(
       GetSupportMessagesQuery request,
       CancellationToken cancellationToken);
    Task<int> GetUnreadCountAsync(CancellationToken ct);
    Task<Guid?> GetUserSupportConversationIdAsync(CancellationToken cancellationToken);
    Task<Guid> CreateGroupConversationAsync(
        CreateGroupConversationCommand command,
        CancellationToken ct);
    Task AddParticipantsToGroupAsync(
        AddGroupParticipantsCommand command,
        CancellationToken ct);

    Task<PaginatedList<GroupParticipantResponse>> GetGroupParticipantsAsync(
        GetGroupParticipantsQuery query,
        CancellationToken cancellationToken);

    Task<PaginatedList<GroupParticipantResponse>> SearchPeopleAsync(
        SearchPeopleQuery query,
        CancellationToken cancellationToken);

    Task UpdateGroupConversationAsync(
        UpdateGroupConversationCommand command,
        CancellationToken ct);

    Task RemoveGroupParticipantAsync(
        RemoveGroupParticipantCommand command,
        CancellationToken ct);

    Task LeaveGroupConversationAsync(
        LeaveGroupConversationCommand command,
        CancellationToken ct);

    Task BlockUserAsync(
        BlockUserCommand command,
        CancellationToken ct);

    Task UnblockUserAsync(
        UnblockUserCommand command,
        CancellationToken ct);

    Task DeleteConversationAsync(
        DeleteConversationCommand command,
        CancellationToken ct);
}
