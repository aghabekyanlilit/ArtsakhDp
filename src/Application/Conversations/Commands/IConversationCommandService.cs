using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Responses;

namespace ArtsakhApp.Application.Conversations.Commands;

public interface IConversationCommandService
{
    Task<Result<ChatMessageResponse>> SendMessageAsync(SendMessageCommand command, CancellationToken cancellationToken);
    Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken);
    Task<Guid> CreateGroupConversationAsync(CreateGroupConversationCommand command, CancellationToken ct);
    Task AddParticipantsToGroupAsync(AddGroupParticipantsCommand command, CancellationToken ct);
    Task UpdateGroupConversationAsync(UpdateGroupConversationCommand command, CancellationToken ct);
    Task DeleteGroupPhotoAsync(DeleteGroupPhotoCommand command, CancellationToken ct);
    Task RemoveGroupParticipantAsync(RemoveGroupParticipantCommand command, CancellationToken ct);
    Task LeaveGroupConversationAsync(LeaveGroupConversationCommand command, CancellationToken ct);
    Task BlockUserAsync(BlockUserCommand command, CancellationToken ct);
    Task UnblockUserAsync(UnblockUserCommand command, CancellationToken ct);
    Task BlockGroupChatAsync(BlockGroupChatCommand command, CancellationToken ct);
    Task UnblockGroupChatAsync(UnblockGroupChatCommand command, CancellationToken ct);
    Task DeleteConversationAsync(DeleteConversationCommand command, CancellationToken ct);
}
