using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationCommandService
{
    private async Task NotifyParticipants(
        Conversation conversation,
        ChatMessage message,
        CancellationToken ct)
    {
        var participantIds = conversation.Participants
            .Where(p => p.LeftAt == null || message.CreatedAt <= p.LeftAt)
            .Select(p => p.UserId)
            .ToList();

        List<string> employeeIds = new();

        if (conversation.Type == ConversationType.Support)
        {
            employeeIds = await (
                from u in context.Users
                join ur in context.AspNetUserRoles on u.Id equals ur.UserId
                join r in context.AspNetRoles on ur.RoleId equals r.Id
                where u.EmployeeProfile != null || r.Name == Roles.SuperAdmin
                select u.Id
            ).Distinct().ToListAsync(ct);
        }

        var targetIds = participantIds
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

        foreach (var targetId in targetIds)
        {
            var conversationResponse = await BuildConversationSidebarDtoAsync(conversation, targetId, ct);

            await hubContext.Clients.User(targetId)
                .SendAsync("ReceiveConversationUpdate", conversationResponse, ct);
        }
    }

    private async Task<ChatMessageSignalRDto?> BuildSignalRDto(
        Guid messageId,
        CancellationToken ct)
    { 
        var data = await (from m in context.ChatMessages
                          join u in context.Users on m.SenderId equals u.Id
                          where m.Id == messageId
                          select new
                          {
                              m.Id,
                              m.ConversationId,
                              m.SenderId,
                              m.Body,
                              m.CreatedAt,
                              m.IsSystemMessage,
                              u.UserName,
                              u.EmployeeProfile,
                              IsAdmin = context.AspNetUserRoles.Any(ur =>
                                  ur.UserId == u.Id &&
                                  context.AspNetRoles.Any(r => r.Id == ur.RoleId && r.Name == Roles.SuperAdmin)),
                              Translations = u.Person != null ? u.Person.PersonTranslations : null
                          }).FirstOrDefaultAsync(ct);

        if (data == null) return null;

        string senderName = data.EmployeeProfile != null
            ? $"{data.EmployeeProfile.FirstName} {data.EmployeeProfile.LastName}"
            : data.Translations?.FirstOrDefault()?.FirstName + " " + data.Translations?.FirstOrDefault()?.LastName
              ?? data.UserName
              ?? "Unknown";

        return new ChatMessageSignalRDto
        {
            Id = data.Id,
            ConversationId = data.ConversationId,
            SenderId = data.SenderId,
            SenderName = senderName,
            Body = data.Body,
            CreatedAt = data.CreatedAt,
            IsEmployee = data.EmployeeProfile != null || data.IsAdmin,
            IsSystemMessage = data.IsSystemMessage
        };
    }

    private async Task<ConversationResponse> BuildConversationSidebarDtoAsync(
        Conversation conversation,
        string recipientUserId,
        CancellationToken cancellationToken)
    {
        var recipient = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == recipientUserId, cancellationToken)
             ?? throw new Exception($"User {recipientUserId} not found");

        var langCode = LanguageHelper.ToCode(recipient.PreferredLanguage);

        string displayName = "Unknown";
        FileMetadataResponse? profilePhoto = null;
        ParticipantResponse? participantDto = null;

        if (conversation.Type == ConversationType.Group)
        {
            displayName = conversation.Name ?? "Unnamed Group";
        }
        else
        {
            var participant = conversation.Participants
                .FirstOrDefault(p => p.UserId != recipientUserId)
                ?? conversation.Participants.FirstOrDefault();

            if (participant?.User != null)
            {
                displayName = participant.User.EmployeeProfile != null
                     ? $"{participant.User.EmployeeProfile.FirstName} {participant.User.EmployeeProfile.LastName}"
                     : participant.User.Person?.PersonTranslations
                         .Where(t => t.Language == langCode)
                         .Select(t => $"{t.FirstName} {t.LastName}")
                         .FirstOrDefault()
                       ?? participant.User.Person?.PersonTranslations
                         .Select(t => $"{t.FirstName} {t.LastName}")
                         .FirstOrDefault()
                       ?? participant.User.UserName
                       ?? "Unknown";

                if (participant.User.ProfilePhoto != null)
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

                participantDto = new ParticipantResponse
                {
                    UserId = participant.UserId,
                    PhoneNumber = participant.User?.UserName ?? "",
                    LastReadAt = participant.LastReadAt,
                    ProfilePhoto = profilePhoto,
                    Status = GetUserStatus(participant.User!) 
                };
            }
        }

        var recipientParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == recipientUserId);

        var lastMessageEntity = conversation.Messages
            .Where(m => recipientParticipant == null || recipientParticipant.LeftAt == null || m.CreatedAt <= recipientParticipant.LeftAt)
            .OrderByDescending(m => m.CreatedAt)
            .FirstOrDefault();

        ChatMessageResponse? lastMessageDto = null;
        if (lastMessageEntity != null)
        {
            string displayBody = lastMessageEntity.IsSystemMessage
                ? LocalizeSystemMessage(lastMessageEntity.Body, langCode)
                : lastMessageEntity.Body;

            lastMessageDto = new ChatMessageResponse
            {
                Id = lastMessageEntity.Id,
                SenderId = lastMessageEntity.SenderId,
                Body = displayBody,
                CreatedAt = lastMessageEntity.CreatedAt,
                ConversationId = conversation.Id,
                IsSystemMessage = lastMessageEntity.IsSystemMessage
            };
        }

        var userRecord = conversation.Participants.FirstOrDefault(p => p.UserId == recipientUserId);
        var lastReadAt = userRecord?.LastReadAt ?? DateTimeOffset.MinValue;
        int unreadCount = conversation.Messages
            .Count(m => m.SenderId != recipientUserId && 
                        m.CreatedAt > lastReadAt &&
                        (userRecord?.LeftAt == null || m.CreatedAt <= userRecord.LeftAt));

        return new ConversationResponse
        {
            Id = conversation.Id,
            Type = conversation.Type,
            DisplayName = displayName,
            CreatedAt = conversation.CreatedAt,
            Participant = participantDto,
            LastMessage = lastMessageDto,
            UnreadMessagesCount = unreadCount
        };
    }

    private string LocalizeSystemMessage(string key, string langCode)
    {
        return key switch
        {
            "SYS_MSG_GROUP_CREATED" => langCode switch
            {
                "hy" => "խումբը ստեղծված է",
                "ru" => "создал(а) группу",
                _ => "created this group"
            },

            "SYS_MSG_GROUP_UPDATED" => langCode switch
            {
                "hy" => "թարմացրեց խումբը",
                "ru" => "обновил(а) группу",
                _ => "updated the group"
            },

            "SYS_MSG_USER_ADDED" => langCode switch
            {
                "hy" => "ավելացրեց մասնակից",
                "ru" => "добавил(а) участника",
                _ => "added a member"
            },

            "SYS_MSG_USER_REMOVED" => langCode switch
            {
                "hy" => "հեռացրեց մասնակցին",
                "ru" => "удалил(а) участника",
                _ => "removed a member"
            },

            "SYS_MSG_USER_LEFT" => langCode switch
            {
                "hy" => "լքեց խումբը",
                "ru" => "покинул(а) группу",
                _ => "left the group"
            },

            _ => key
        };
    }
    private UserConversationStatus GetUserStatus(User user)
    {
        if (user.DisableDate.HasValue)
        {
            return UserConversationStatus.Blocked;
        }

        if (user.Person?.MergedToPersonId != null)
        {
            return UserConversationStatus.Merged;
        }

        return UserConversationStatus.Active;
    }
}
