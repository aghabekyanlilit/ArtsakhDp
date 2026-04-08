using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;

namespace ArtsakhApp.Application.Conversations.Queries;

public interface IConversationQueryService
{
    Task<List<ConversationResponse>> GetConversationsAsync(GetConversationQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<ConversationResponse>> GetUserConversationsAsync(GetUserConversationsQuery request, CancellationToken cancellationToken);
    Task<PaginatedList<ChatMessageResponse>> GetMessagesAsync(GetMessagesQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<ChatMessageResponse>> GetAllSupportMessages(GetSupportMessagesQuery request, CancellationToken cancellationToken);
    Task<int> GetUnreadCountAsync(CancellationToken ct);
    Task<Guid?> GetUserSupportConversationIdAsync(CancellationToken cancellationToken);
    Task<PaginatedList<GroupParticipantResponse>> GetGroupParticipantsAsync(GetGroupParticipantsQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<EmployeeGroupConversationResponse>> GetGroupConversationsForEmployeeAsync(GetGroupConversationsQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<GroupParticipantResponse>> SearchPeopleAsync(SearchPeopleQuery query, CancellationToken cancellationToken);
}
