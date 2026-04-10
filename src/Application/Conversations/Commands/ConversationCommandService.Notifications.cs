using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationCommandService
{
    private class PersonTranslationInternalDto
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? MiddleName { get; set; }
        public string? Language { get; set; }
    }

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
                              Translations = u.Person != null ? u.Person.PersonTranslations.Select(t => new PersonTranslationInternalDto
                              {
                                  FirstName = t.FirstName,
                                  LastName = t.LastName,
                                  MiddleName = t.MiddleName,
                                  Language = t.Language
                              }) : null,
                              ConversationType = m.Conversation.Type,
                              Avatar = u.ProfilePhoto != null ? new
                              {
                                  u.ProfilePhoto.Id,
                                  u.ProfilePhoto.Filename,
                                  u.ProfilePhoto.Path,
                                  u.ProfilePhoto.Extenstion,
                                  u.ProfilePhoto.FileSize
                              } : null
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

        List<PersonTranslationResponse>? senderTranslations = null;
        if (data.Translations != null)
        {
            senderTranslations = new List<PersonTranslationResponse>();
            foreach (var t in data.Translations)
            {
                senderTranslations.Add(new PersonTranslationResponse
                {
                    FirstName = t.FirstName ?? "",
                    LastName = t.LastName ?? "",
                    MiddleName = t.MiddleName ?? "",
                    Language = LanguageHelper.FromCode(t.Language ?? "hy")
                });
            }
        }

        return new ChatMessageSignalRDto
        {
            Id = data.Id,
            ConversationId = data.ConversationId,
            SenderId = data.SenderId,
            SenderName = senderName,
            SenderTranslations = senderTranslations,
            Body = body,
            CreatedAt = data.CreatedAt,
            IsEmployee = data.EmployeeProfile != null || data.IsAdmin,
            IsSystemMessage = data.IsSystemMessage,
            SenderAvatarPhoto = (data.ConversationType == ConversationType.Group && !data.IsSystemMessage && data.Avatar != null)
                ? new FileMetadataResponse
                {
                    Id = data.Avatar.Id,
                    Filename = data.Avatar.Filename,
                    Path = data.Avatar.Path,
                    Extenstion = data.Avatar.Extenstion,
                    FileSize = data.Avatar.FileSize,
                    CopyPath = $"{fileMetadataUrlHelper.GetFileMetadataCopyPath()}/{data.Avatar.Path}"
                }
                : null
        };
    }

    private async Task<string> HydrateSystemMessageBodyAsync(string body, string? senderId, string senderName, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(body)) return body;

        var deserializeOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var serializeOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, object>>(body, deserializeOptions);
            if (data == null) return body;

            var paramsKey = data.Keys.FirstOrDefault(k => k.Equals("params", StringComparison.OrdinalIgnoreCase));
            if (paramsKey != null && data[paramsKey] is JsonElement paramsElem && paramsElem.ValueKind == JsonValueKind.Object)
            {
                var newParams = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in paramsElem.EnumerateObject())
                {
                    newParams[prop.Name] = prop.Value.ValueKind == JsonValueKind.String ? prop.Value.GetString()! : prop.Value;

                    if (prop.Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == JsonValueKind.String)
                    {
                        var id = prop.Value.GetString()!;
                        var userData = await GetUserDataAsync(id, ct);
                        
                        var nameKey = prop.Name.EndsWith("Id", StringComparison.Ordinal) 
                            ? prop.Name.Substring(0, prop.Name.Length - 2) + "Name"
                            : prop.Name.ToLower().EndsWith("id")
                                ? prop.Name.Substring(0, prop.Name.Length - 2) + "Name"
                                : prop.Name + "Name";
                        
                        newParams[nameKey] = userData.Name;

                        var translationsKey = nameKey + "Translations";
                        newParams[translationsKey] = userData.Translations!;
                    }
                }
                
                if (!string.IsNullOrEmpty(senderId))
                {
                    var senderData = await GetUserDataAsync(senderId, ct);
                    if (!newParams.ContainsKey("senderName")) newParams["senderName"] = senderData.Name;
                    if (!newParams.ContainsKey("senderNameTranslations")) newParams["senderNameTranslations"] = senderData.Translations!;
                }
                
                data[paramsKey] = newParams;
                return JsonSerializer.Serialize(data, serializeOptions);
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
        List<PersonTranslationResponse>? displayNameTranslations = null;
        FileMetadataResponse? profilePhoto = null;
        FileMetadataResponse? groupPhoto = null;
        ParticipantResponse? participantDto = null;

        if (conversation.Type == ConversationType.Group)
        {
            displayName = conversation.Name ?? "Unnamed Group";
            if (conversation.GroupPhoto != null)
            {
                var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                groupPhoto = new FileMetadataResponse
                {
                    Id = conversation.GroupPhoto.Id,
                    Filename = conversation.GroupPhoto.Filename,
                    Path = conversation.GroupPhoto.Path,
                    FileSize = conversation.GroupPhoto.FileSize,
                    Extenstion = conversation.GroupPhoto.Extenstion,
                    CopyPath = $"{copyPath}/{conversation.GroupPhoto.Path}"
                };
            }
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

                            displayNameTranslations = customerParticipant.User.EmployeeProfile != null
                                ? GetEmployeeTranslations(customerParticipant.User.EmployeeProfile)
                                : customerParticipant.User.Person?.PersonTranslations
                                    .Select(t => new PersonTranslationResponse
                                    {
                                        Language = LanguageHelper.FromCode(t.Language),
                                        FirstName = t.FirstName,
                                        LastName = t.LastName,
                                        MiddleName = t.MiddleName
                                    }).ToList();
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

                    displayNameTranslations = participant.User.EmployeeProfile != null
                        ? GetEmployeeTranslations(participant.User.EmployeeProfile)
                        : participant.User.Person?.PersonTranslations
                            .Select(t => new PersonTranslationResponse
                            {
                                Language = LanguageHelper.FromCode(t.Language),
                                FirstName = t.FirstName,
                                LastName = t.LastName,
                                MiddleName = t.MiddleName
                            }).ToList();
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
                var sData = await GetUserDataAsync(lastMessageEntity.SenderId, cancellationToken);
                displayBody = await HydrateSystemMessageBodyAsync(displayBody, lastMessageEntity.SenderId, sData.Name, cancellationToken);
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
            DisplayNameTranslations = displayNameTranslations,
            GroupPhoto = groupPhoto,
            CreatedAt = conversation.CreatedAt,
            Participant = participantDto,
            LastMessage = lastMessageDto,
            UnreadMessagesCount = conversation.Messages.Count(m =>
                m.SenderId != recipientUserId &&
                m.CreatedAt > (conversation.Participants.FirstOrDefault(p => p.UserId == recipientUserId)?.LastReadAt ?? DateTimeOffset.MinValue)),
            IsGroupAdmin = conversation.CreatedBy == recipientUserId,
            IsLeft = conversation.Participants.FirstOrDefault(p => p.UserId == recipientUserId)?.LeftAt != null
        };
    }

    private List<PersonTranslationResponse> GetEmployeeTranslations(EmployeeProfile employee)
    {
        return new List<PersonTranslationResponse>
        {
            new PersonTranslationResponse { Language = Language.Hy, FirstName = employee.FirstName, LastName = employee.LastName },
            new PersonTranslationResponse { Language = Language.Ru, FirstName = employee.FirstName, LastName = employee.LastName },
            new PersonTranslationResponse { Language = Language.En, FirstName = employee.FirstName, LastName = employee.LastName }
        };
    }

    private async Task<(string Name, List<PersonTranslationResponse>? Translations)> GetUserDataAsync(string userId, CancellationToken ct)
    {
        var user = await context.Users
            .AsNoTracking()
            .Include(u => u.EmployeeProfile)
            .Include(u => u.Person.PersonTranslations)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user == null) return ("Unknown", null);

        var translations = user.Person?.PersonTranslations?.Select(t => new PersonTranslationResponse
        {
            FirstName = t.FirstName,
            LastName = t.LastName,
            Language = LanguageHelper.FromCode(t.Language)
        }).ToList();

        if (user.EmployeeProfile != null)
            return ($"{user.EmployeeProfile.FirstName} {user.EmployeeProfile.LastName}", translations);

        if (translations != null && translations.Any())
        {
            var translation = translations.FirstOrDefault(t => t.Language == Language.Hy) 
                           ?? translations.FirstOrDefault(t => t.Language == Language.En)
                           ?? translations.First();
            
            return ($"{translation.FirstName} {translation.LastName}", translations);
        }

        return (user.UserName ?? "Unknown", translations);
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
