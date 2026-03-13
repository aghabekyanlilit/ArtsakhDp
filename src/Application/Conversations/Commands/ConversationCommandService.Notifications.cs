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

        var body = data.Body;
        if (data.IsSystemMessage)
        {
            body = await HydrateSystemMessageBodyAsync(body, data.SenderId, senderName, ct);
        }

        return new ChatMessageSignalRDto
        {
            Id = data.Id,
            ConversationId = data.ConversationId,
            SenderId = data.SenderId,
            SenderName = senderName,
            Body = body,
            CreatedAt = data.CreatedAt,
            IsEmployee = data.EmployeeProfile != null || data.IsAdmin,
            IsSystemMessage = data.IsSystemMessage
        };
    }

    private async Task<string> HydrateSystemMessageBodyAsync(string body, string? senderId, string senderName, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(body)) return body;

        var deserializeOptions = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var serializeOptions = new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };

        try
        {
            var data = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(body, deserializeOptions);
            if (data == null) return body;

            var paramsKey = data.Keys.FirstOrDefault(k => k.Equals("params", StringComparison.OrdinalIgnoreCase));
            if (paramsKey != null && data[paramsKey] is System.Text.Json.JsonElement paramsElem && paramsElem.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                var newParams = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in paramsElem.EnumerateObject())
                {
                    newParams[prop.Name] = prop.Value.ValueKind == System.Text.Json.JsonValueKind.String ? prop.Value.GetString()! : prop.Value;

                    if (prop.Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        var id = prop.Value.GetString()!;
                        var name = await GetUserNameAsync(id, ct);
                        
                        var nameKey = prop.Name.EndsWith("Id", StringComparison.Ordinal) 
                            ? prop.Name.Substring(0, prop.Name.Length - 2) + "Name"
                            : prop.Name.ToLower().EndsWith("id")
                                ? prop.Name.Substring(0, prop.Name.Length - 2) + "Name"
                                : prop.Name + "Name";
                        newParams[nameKey] = name;
                    }
                }
                
                if (!string.IsNullOrEmpty(senderId))
                {
                    if (!newParams.ContainsKey("senderName")) newParams["senderName"] = senderName;
                }
                
                data[paramsKey] = newParams;
                return System.Text.Json.JsonSerializer.Serialize(data, serializeOptions);
            }
        }
        catch { }

        return body;
    }

    private async Task<ConversationResponse> BuildConversationSidebarDtoAsync(
        Conversation conversation,
        string recipientUserId,
        CancellationToken cancellationToken)
    {
        var recipient = await context.Users
            .AsNoTracking()
            .Include(u => u.EmployeeProfile)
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
                if (conversation.Type == ConversationType.Support)
                {
                    var isEmployeeRecipient = recipient.EmployeeProfile != null ||
                                               await context.AspNetUserRoles.AnyAsync(ur => ur.UserId == recipientUserId && context.AspNetRoles.Any(r => r.Id == ur.RoleId && r.Name == Roles.SuperAdmin), cancellationToken);

                    if (isEmployeeRecipient)
                    {
                        var participantIds = conversation.Participants.Select(p => p.UserId).ToList();
                        var superAdminIds = await context.AspNetUserRoles
                            .Where(ur => participantIds.Contains(ur.UserId))
                            .Join(context.AspNetRoles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur, r })
                            .Where(x => x.r.Name == Roles.SuperAdmin)
                            .Select(x => x.ur.UserId)
                            .ToListAsync(cancellationToken);

                        var customerParticipant = conversation.Participants
                            .FirstOrDefault(p => p.User != null && p.User.EmployeeProfile == null && !superAdminIds.Contains(p.UserId));

                        if (customerParticipant?.User != null)
                        {
                            displayName = customerParticipant.User.EmployeeProfile != null
                                 ? $"{customerParticipant.User.EmployeeProfile.FirstName} {customerParticipant.User.EmployeeProfile.LastName}"
                                 : customerParticipant.User.Person?.PersonTranslations
                                     .Where(t => t.Language == langCode)
                                     .Select(t => $"{t.FirstName} {t.LastName}")
                                     .FirstOrDefault()
                                   ?? customerParticipant.User.Person?.PersonTranslations
                                     .Select(t => $"{t.FirstName} {t.LastName}")
                                     .FirstOrDefault()
                                   ?? customerParticipant.User.UserName
                                   ?? "Unknown";
                        }
                    }
                }
                else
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
                }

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
            string displayBody = lastMessageEntity.Body;

            if (lastMessageEntity.IsSystemMessage && !string.IsNullOrEmpty(lastMessageEntity.Body))
            {
                var sName = await GetUserNameAsync(lastMessageEntity.SenderId, cancellationToken);
                displayBody = await HydrateSystemMessageBodyAsync(displayBody, lastMessageEntity.SenderId, sName, cancellationToken);
            }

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
            UnreadMessagesCount = unreadCount,
            IsLeft = recipientParticipant?.LeftAt != null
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
