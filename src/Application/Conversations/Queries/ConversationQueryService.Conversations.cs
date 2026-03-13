using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationQueryService
{
    public async Task<PaginatedList<ConversationResponse>> GetUserConversationsAsync(
        GetUserConversationsQuery request,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(request.Language);
        var currentUserId = currentUserService.Id;
        var isEmployee = currentUserService.IsEmployee();

        var conversationIdsQuery = context.Conversations
             .AsNoTracking()
             .Where(c =>
                (isEmployee && c.Type == ConversationType.Support) ||
                c.Participants.Any(p => p.UserId == currentUserId)
             )
             .Select(c => new
             {
                 c.Id,
                 c.CreatedAt,
                 LastMessageCreatedAt = c.Messages
                     .Where(m => (isEmployee && c.Type == ConversationType.Support) || c.Participants.Any(p => p.UserId == currentUserId && (p.LeftAt == null || m.CreatedAt <= p.LeftAt)))
                     .OrderByDescending(m => m.CreatedAt)
                     .Select(m => (DateTimeOffset?)m.CreatedAt)
                     .FirstOrDefault()
             })
             .OrderByDescending(x => x.LastMessageCreatedAt ?? x.CreatedAt)
             .Select(x => x.Id);

        var totalCount = await conversationIdsQuery.CountAsync(cancellationToken);

        var pagedConversationIds = await conversationIdsQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        if (!pagedConversationIds.Any())
            return new PaginatedList<ConversationResponse>(new List<ConversationResponse>(), totalCount, request.PageNumber, request.PageSize);

        var conversations = await context.Conversations
            .AsNoTracking()
            .Include(c => c.Messages)
            .Where(c => pagedConversationIds.Contains(c.Id))
            .Select(c => new
            {
                Conversation = c,
                GroupPhoto = c.Type == ConversationType.Group && c.GroupPhoto != null ? new
                {
                    c.GroupPhoto.Id,
                    c.GroupPhoto.Filename,
                    c.GroupPhoto.Path,
                    c.GroupPhoto.FileSize,
                    c.GroupPhoto.Extenstion
                } : null,
                LastMessage = c.Messages
                    .Where(m => (isEmployee && c.Type == ConversationType.Support) || c.Participants.Any(p => p.UserId == currentUserId && (p.LeftAt == null || m.CreatedAt <= p.LeftAt)))
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => new
                    {
                        m.Id,
                        m.SenderId,
                        m.IsSystemMessage,
                        SenderUserName = m.Sender.UserName,
                        SenderEmployeeFirstName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.FirstName : null,
                        SenderEmployeeLastName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.LastName : null,
                        SenderPersonTranslations = m.Sender.Person.PersonTranslations,
                        m.Body,
                        m.CreatedAt
                    })
                    .FirstOrDefault(),
                OtherParticipant = c.Type == ConversationType.Group
                    ? null : c.Participants
                    .Where(p => (isEmployee && c.Type == ConversationType.Support)
                        ? (p.User.EmployeeProfile == null && !context.AspNetUserRoles.Any(ur => ur.UserId == p.UserId && context.AspNetRoles.Any(r => r.Id == ur.RoleId && r.Name == Roles.SuperAdmin)))
                        : (p.UserId != currentUserId))
                    .Select(p => new
                    {
                        p.UserId,
                        Translations = p.User.Person.PersonTranslations,
                        EmployeeProfile = p.User.EmployeeProfile,
                        p.LastReadAt,
                        p.User.UserName,
                        ProfilePhoto = p.User.ProfilePhoto != null ? new
                        {
                            p.User.ProfilePhoto.Id,
                            p.User.ProfilePhoto.Filename,
                            p.User.ProfilePhoto.Path,
                            p.User.ProfilePhoto.FileSize,
                            p.User.ProfilePhoto.Extenstion
                        } : null,
                        IsBlocked = p.User.DisableDate.HasValue,
                        IsBlockedByMe = context.UserBlocks.Any(ub => ub.BlockerId == currentUserId && ub.BlockedId == p.UserId),
                        MergedToUserId = p.User.Person.MergedToPersonId,
                    })
                    .FirstOrDefault(),
                UserParticipant = c.Participants
                    .Where(p => p.UserId == currentUserId)
                    .Select(p => new { p.LastReadAt, p.LeftAt })
                    .FirstOrDefault(),
                IsCurrentUserAdmin = c.CreatedBy == currentUserId
            })
            .ToListAsync(cancellationToken);

        var projected = conversations
            .Select(c =>
            {
                string? displayName = c.Conversation.Type == ConversationType.Group
                    ? c.Conversation.Name
                    : (isEmployee || c.Conversation.Type != ConversationType.Support)
                        ? c.OtherParticipant?.EmployeeProfile != null
                            ? $"{c.OtherParticipant.EmployeeProfile.FirstName} {c.OtherParticipant.EmployeeProfile.LastName}"
                            : c.OtherParticipant?.Translations
                                .Where(t => t.Language == langCode)
                                .Select(t => t.FirstName + " " + t.LastName)
                                .FirstOrDefault()
                              ?? c.OtherParticipant?.Translations
                                .Select(t => t.FirstName + " " + t.LastName)
                                .FirstOrDefault()
                              ?? c.OtherParticipant?.UserName
                        : null;

                FileMetadataResponse? groupPhoto = null;
                if (c.Conversation.Type == ConversationType.Group && c.GroupPhoto != null)
                {
                    var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                    groupPhoto = new FileMetadataResponse
                    {
                        Id = c.GroupPhoto.Id,
                        Filename = c.GroupPhoto.Filename,
                        Path = c.GroupPhoto.Path,
                        Extenstion = c.GroupPhoto.Extenstion,
                        FileSize = c.GroupPhoto.FileSize,
                        CopyPath = $"{copyPath}/{c.GroupPhoto.Path}"
                    };
                }

                FileMetadataResponse? profilePhoto = null;
                if (c.Conversation.Type != ConversationType.Group && c.OtherParticipant?.ProfilePhoto != null)
                {
                    var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                    profilePhoto = new FileMetadataResponse
                    {
                        Id = c.OtherParticipant.ProfilePhoto.Id,
                        Path = c.OtherParticipant.ProfilePhoto.Path,
                        CopyPath = $"{copyPath}/{c.OtherParticipant.ProfilePhoto.Path}"
                    };
                }

                string? senderName = null;
                string displayBody = c.LastMessage?.Body ?? "";

                if (c.LastMessage != null)
                {
                    displayBody = c.LastMessage.Body;

                    senderName = (isEmployee || c.Conversation.Type != ConversationType.Support || c.LastMessage.SenderEmployeeFirstName == null)
                        ? c.LastMessage.SenderEmployeeFirstName != null
                            ? c.LastMessage.SenderEmployeeFirstName + " " + c.LastMessage.SenderEmployeeLastName
                            : c.LastMessage.SenderPersonTranslations != null && c.LastMessage.SenderPersonTranslations.Any()
                                ? c.LastMessage.SenderPersonTranslations
                                    .Where(t => t.Language == langCode)
                                    .Select(t => t.FirstName + " " + t.LastName)
                                    .FirstOrDefault()
                                  ?? c.LastMessage.SenderPersonTranslations
                                    .Select(t => t.FirstName + " " + t.LastName)
                                    .FirstOrDefault()
                                : c.LastMessage.SenderUserName ?? "Unknown"
                        : null;
                }

                return new ConversationResponse
                {
                    Id = c.Conversation.Id,
                    Type = c.Conversation.Type,
                    DisplayName = displayName,
                    GroupPhoto = groupPhoto,
                    CreatedAt = c.Conversation.CreatedAt,
                    Participant = c.Conversation.Type == ConversationType.Group ? null : new ParticipantResponse
                    {
                        UserId = c.OtherParticipant?.UserId ?? "",
                        LastReadAt = c.OtherParticipant?.LastReadAt,
                        ProfilePhoto = profilePhoto,
                        PhoneNumber = c.OtherParticipant?.UserName ?? "",
                        Status = c.OtherParticipant?.IsBlocked ?? false ? UserConversationStatus.Blocked : 
                                 c.UserParticipant?.LeftAt != null ? UserConversationStatus.Left : UserConversationStatus.Active,
                        IsBlockedByMe = c.OtherParticipant?.IsBlockedByMe ?? false
                    },
                    LastMessage = c.LastMessage == null ? null : new ChatMessageResponse
                    {
                        Id = c.LastMessage.Id,
                        SenderId = c.LastMessage.SenderId,
                        SenderName = senderName,
                        Body = displayBody,
                        CreatedAt = c.LastMessage.CreatedAt,
                        IsSystemMessage = c.LastMessage.IsSystemMessage
                    },
                    UnreadMessagesCount = c.LastMessage == null
                        ? 0
                        : c.Conversation.Messages.Count(m =>
                            m.SenderId != currentUserId &&
                            m.CreatedAt > (c.UserParticipant?.LastReadAt ?? DateTimeOffset.MinValue) &&
                            (c.UserParticipant?.LeftAt == null || m.CreatedAt <= c.UserParticipant.LeftAt)),
                    IsGroupAdmin = c.IsCurrentUserAdmin,
                    IsLeft = c.UserParticipant?.LeftAt != null
                };
            })
            .OrderByDescending(c => c.LastMessage?.CreatedAt ?? c.CreatedAt)
            .ToList();

        var isCustomer = !isEmployee;
        await HydrateSystemMessagesAsync(projected.Where(c => c.LastMessage != null).Select(c => c.LastMessage!), langCode, isCustomer, cancellationToken);

        return new PaginatedList<ConversationResponse>(projected, totalCount, request.PageNumber, request.PageSize);
    }

    public async Task<List<ConversationResponse>> GetConversationsAsync(
        GetConversationQuery query,
        CancellationToken cancellationToken)
    {
        //TODO: pagination
        var search = query.Search?.Trim()?.ToLower() ?? "";
        var langCode = LanguageHelper.ToCode(query.Language);
        var currentUserId = currentUserService.Id!;

        if (string.IsNullOrEmpty(search))
        {
            return new List<ConversationResponse>();
        }

        var existingGroups = await context.Conversations
            .AsNoTracking()
            .Include(c => c.GroupPhoto)
            .Include(c => c.Participants)
            .Include(c => c.Messages.OrderByDescending(m => m.CreatedAt).Take(1))
            .Where(c => c.Type == ConversationType.Group &&
                        c.Participants.Any(p => p.UserId == currentUserId) &&
                        (c.Name!.ToLower() == search))
            .ToListAsync(cancellationToken);

        var users = await context.Users
            .AsNoTracking()
            .Where(u => u.Id != currentUserId && (
                (u.UserName != null && (u.UserName.ToLower() == search || u.UserName.ToLower() == "+" + search)) ||
                (u.Email != null && u.Email.ToLower() == search) ||
                u.Person.PersonTranslations.Any(t =>
                    (t.FirstName.Trim().ToLower() + " " + t.LastName.Trim().ToLower()) == search ||
                    (t.LastName.Trim().ToLower() + " " + t.FirstName.Trim().ToLower()) == search) ||
                (u.EmployeeProfile != null && (
                    (u.EmployeeProfile.FirstName.ToLower() + " " + u.EmployeeProfile.LastName.ToLower()) == search ||
                    (u.EmployeeProfile.LastName.ToLower() + " " + u.EmployeeProfile.FirstName.ToLower()) == search))
            ) && u.DisableDate == null && !context.AspNetUserRoles.Any(ur => ur.UserId == u.Id && context.AspNetRoles.Any(r => r.Id == ur.RoleId && r.Name == Roles.SuperAdmin)))
            .Select(u => new
            {
                User = u,
                Translations = u.Person.PersonTranslations,
                u.EmployeeProfile,
                u.ProfilePhoto,
                IsBlockedByMe = context.UserBlocks.Any(ub => ub.BlockerId == currentUserId && ub.BlockedId == u.Id)
            })
            .ToListAsync(cancellationToken);

        var result = new List<ConversationResponse>();

        foreach (var group in existingGroups)
        {
            FileMetadataResponse? groupPhoto = null;
            if (group.GroupPhoto != null)
            {
                groupPhoto = new FileMetadataResponse
                {
                    Id = group.GroupPhoto.Id,
                    Filename = group.GroupPhoto.Filename,
                    Path = group.GroupPhoto.Path,
                    Extenstion = group.GroupPhoto.Extenstion,
                    FileSize = group.GroupPhoto.FileSize,
                    CopyPath = $"{fileMetadataUrlHelper.GetFileMetadataCopyPath()}/{group.GroupPhoto.Path}"
                };
            }

            var lastMsg = group.Messages.FirstOrDefault();
            var groupPart = group.Participants.FirstOrDefault(p => p.UserId == currentUserId);
            result.Add(new ConversationResponse
            {
                Id = group.Id,
                Type = group.Type,
                DisplayName = group.Name,
                GroupPhoto = groupPhoto,
                CreatedAt = group.CreatedAt,
                LastMessage = lastMsg == null ? null : new ChatMessageResponse
                {
                    Id = lastMsg.Id,
                    Body = lastMsg.Body,
                    CreatedAt = lastMsg.CreatedAt,
                    IsSystemMessage = lastMsg.IsSystemMessage
                },
                IsGroupAdmin = group.CreatedBy == currentUserId,
                IsLeft = groupPart?.LeftAt != null
            });
        }

        foreach (var userData in users)
        {
            var directChat = await context.Conversations
                .AsNoTracking()
                .Include(c => c.Messages.OrderByDescending(m => m.CreatedAt).Take(1))
                .Include(c => c.Participants)
                .FirstOrDefaultAsync(c =>
                    c.Type == ConversationType.Direct &&
                    c.Participants.Any(p => p.UserId == currentUserId) &&
                    c.Participants.Any(p => p.UserId == userData.User.Id),
                    cancellationToken);

            string displayName = userData.EmployeeProfile != null
                ? $"{userData.EmployeeProfile.FirstName} {userData.EmployeeProfile.LastName}"
                : userData.Translations.Where(t => t.Language == langCode).Select(t => $"{t.FirstName} {t.LastName}").FirstOrDefault()
                  ?? userData.Translations.Select(t => $"{t.FirstName} {t.LastName}").FirstOrDefault()
                  ?? userData.User.UserName ?? "Unknown";

            FileMetadataResponse? profilePhoto = null;
            if (userData.ProfilePhoto != null)
            {
                profilePhoto = new FileMetadataResponse
                {
                    Id = userData.ProfilePhoto.Id,
                    Filename = userData.ProfilePhoto.Filename,
                    Path = userData.ProfilePhoto.Path,
                    CopyPath = $"{fileMetadataUrlHelper.GetFileMetadataCopyPath()}/{userData.ProfilePhoto.Path}"
                };
            }

            var lastMsg = directChat?.Messages.FirstOrDefault();
            var directPart = directChat?.Participants.FirstOrDefault(p => p.UserId == currentUserId);

            result.Add(new ConversationResponse
            {
                Id = directChat?.Id ?? Guid.Empty,
                Type = ConversationType.Direct,
                DisplayName = displayName,
                CreatedAt = directChat?.CreatedAt ?? DateTimeOffset.UtcNow,
                Participant = new ParticipantResponse
                {
                    UserId = userData.User.Id,
                    PhoneNumber = userData.User.UserName!,
                    ProfilePhoto = profilePhoto,
                    Status = GetUserStatus(userData.User),
                    LastReadAt = directChat?.Participants.FirstOrDefault(p => p.UserId == currentUserId)?.LastReadAt,
                    IsBlockedByMe = userData.IsBlockedByMe
                },
                LastMessage = lastMsg == null ? null : new ChatMessageResponse
                {
                    Id = lastMsg.Id,
                    Body = lastMsg.Body,
                    CreatedAt = lastMsg.CreatedAt
                },
                IsLeft = directPart?.LeftAt != null
            });
        }

        var isCustomer = !currentUserService.IsEmployee();
        await HydrateSystemMessagesAsync(result.Where(c => c.LastMessage != null).Select(c => c.LastMessage!), langCode, isCustomer, cancellationToken);

        return result
            .OrderByDescending(c => c.LastMessage?.CreatedAt ?? DateTimeOffset.MinValue)
            .ThenBy(c => c.DisplayName)
            .ToList();
    }
}
