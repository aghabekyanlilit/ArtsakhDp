using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationService
{
    private async Task NotifyParticipants(
        Conversation conversation,
        ChatMessage message,
        CancellationToken ct)
    {
        var userIds = conversation.Participants
            .Select(p => p.UserId)
            .ToList();

        var employeeIds = await (
            from u in context.Users
            join ur in context.AspNetUserRoles on u.Id equals ur.UserId
            join r in context.AspNetRoles on ur.RoleId equals r.Id
            where
                u.EmployeeProfile != null ||
                r.Name == Roles.SuperAdmin
            select u.Id
        ).Distinct().ToListAsync(ct);

        var targetIds = userIds
            .Concat(employeeIds)
            .Distinct()
            .ToList();

        var dto = await BuildSignalRDto(message.Id, ct);

        await hubContext.Clients.Users(targetIds)
            .SendAsync("ReceiveMessage", new
            {
                ConversationId = conversation.Id,
                Message = dto
            }, ct);

        foreach (var employeeId in employeeIds)
        {
            var conversationResponse = await BuildConversationSidebarDtoAsync(conversation, employeeId, ct);

            await hubContext.Clients.User(employeeId)
                .SendAsync("ReceiveConversationUpdate", conversationResponse, ct);
        }
    }

    private async Task<ChatMessageSignalRDto> BuildSignalRDto(
        Guid messageId,
        CancellationToken ct)
    {
        var query = from m in context.ChatMessages
                    join u in context.Users on m.SenderId equals u.Id
                    join ur in context.AspNetUserRoles on u.Id equals ur.UserId into userRoles
                    from ur in userRoles.DefaultIfEmpty()
                    join r in context.AspNetRoles on ur.RoleId equals r.Id into roles
                    from r in roles.DefaultIfEmpty()
                    where m.Id == messageId
                    select new ChatMessageSignalRDto
                    {
                        Id = m.Id,
                        ConversationId = m.ConversationId,
                        SenderId = m.SenderId,
                        SenderName = u.EmployeeProfile != null
                            ? u.EmployeeProfile!.FirstName + " " + u.EmployeeProfile!.LastName
                            : u.Person.PersonTranslations
                                .Select(t => t.FirstName + " " + t.LastName)
                                .FirstOrDefault()
                              ?? u.UserName
                              ?? "Unknown",
                        Body = m.Body,
                        CreatedAt = m.CreatedAt,
                        IsEmployee = u.EmployeeProfile != null
                                     || r.Name == Roles.SuperAdmin
                    };

        return await query.SingleAsync(ct);
    }

    private async Task<ConversationResponse> BuildConversationSidebarDtoAsync(
        Conversation conversation,
        string recipientUserId,
        CancellationToken cancellationToken)
    {
        var recipient = await context.Users
            .FirstOrDefaultAsync(p => p.Id == recipientUserId, cancellationToken)
             ?? throw new NotFoundException(nameof(Building), recipientUserId);

        var langCode = LanguageHelper.ToCode(recipient.PreferredLanguage);

        var participant = conversation.Participants
            .FirstOrDefault(p => p.User.Person != null)
            ?? conversation.Participants.FirstOrDefault(p => p.User.Id != recipientUserId);

        string participantName =
         participant?.User.EmployeeProfile != null
             ? $"{participant.User.EmployeeProfile.FirstName} {participant.User.EmployeeProfile.LastName}"
             : participant?.User.Person?.PersonTranslations
                 .Where(t => t.Language == langCode)
                 .Select(t => $"{t.FirstName} {t.LastName}")
                 .FirstOrDefault()
               ?? participant?.User.Person?.PersonTranslations
                 .Select(t => $"{t.FirstName} {t.LastName}")
                 .FirstOrDefault()
               ?? participant?.User.UserName
               ?? "Unknown";

        FileMetadataResponse? profilePhoto = null;
        if (participant?.User.ProfilePhoto != null)
        {
            var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
            profilePhoto = new FileMetadataResponse
            {
                Id = participant.User.ProfilePhoto.Id,
                Filename = participant.User.ProfilePhoto.Filename,
                Path = participant.User.ProfilePhoto.Path,
                FileSize = participant.User.ProfilePhoto.FileSize,
                Extenstion = participant.User.ProfilePhoto.Extenstion,
                CopyPath = $"{copyPath}/{participant.User.ProfilePhoto.Path}"
            };
        }

        var lastMessageEntity = conversation.Messages
            .OrderByDescending(m => m.CreatedAt)
            .FirstOrDefault();

        ChatMessageResponse? lastMessage = null;
        if (lastMessageEntity != null)
        {
            string senderName = lastMessageEntity.Sender.EmployeeProfile != null
                ? lastMessageEntity.Sender.EmployeeProfile.FirstName + " " + lastMessageEntity.Sender.EmployeeProfile.LastName
                : lastMessageEntity.Sender.Person?.PersonTranslations
                    .Where(t => t.Language == langCode)
                    .Select(t => t.FirstName + " " + t.LastName)
                    .FirstOrDefault()
                  ?? lastMessageEntity.Sender.Person?.PersonTranslations
                    .Select(t => t.FirstName + " " + t.LastName)
                    .FirstOrDefault()
                  ?? lastMessageEntity.Sender.UserName
                  ?? "Unknown";

            lastMessage = new ChatMessageResponse
            {
                Id = lastMessageEntity.Id,
                SenderId = lastMessageEntity.SenderId,
                SenderName = senderName,
                Body = lastMessageEntity.Body,
                CreatedAt = lastMessageEntity.CreatedAt,
                ConversationId = conversation.Id
            };
        }

        var userLastReadAt = conversation.Participants
            .Where(p => p.UserId == recipientUserId)
            .Select(p => p.LastReadAt)
            .FirstOrDefault();

        int unreadMessagesCount = lastMessage == null || userLastReadAt == null
            ? 0
            : conversation.Messages.Count(m =>
                m.SenderId != recipientUserId && m.CreatedAt > userLastReadAt);

        return new ConversationResponse
        {
            Id = conversation.Id,
            Type = conversation.Type,
            CreatedAt = conversation.CreatedAt,
            Participant = participant == null ? null : new ParticipantResponse
            {
                UserId = participant.UserId,
                DisplayName = participantName,
                PhoneNumber = participant.User.UserName!,
                LastReadAt = participant.LastReadAt,
                ProfilePhoto = profilePhoto
            },
            LastMessage = lastMessage,
            UnreadMessagesCount = unreadMessagesCount
        };
    }
}
