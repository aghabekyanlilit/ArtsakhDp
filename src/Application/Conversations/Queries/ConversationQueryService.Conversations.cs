using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.Application._Common.Mappings;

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
                isEmployee 
                    ? c.Type == ConversationType.Support 
                    : c.Participants.Any(p => p.UserId == currentUserId)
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
                    .Select(p => new { p.LastReadAt, p.LeftAt, p.JoinedAt })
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
                    DisplayNameTranslations = c.OtherParticipant?.EmployeeProfile != null
                        ? GetEmployeeTranslations(c.OtherParticipant.EmployeeProfile)
                        : c.OtherParticipant?.Translations
                            .Select(t => new PersonTranslationResponse
                            {
                                Language = LanguageHelper.FromCode(t.Language),
                                FirstName = t.FirstName,
                                LastName = t.LastName,
                                MiddleName = t.MiddleName
                            }).ToList(),
                    GroupPhoto = groupPhoto,
                    CreatedAt = c.Conversation.CreatedAt,
                    Participant = c.Conversation.Type == ConversationType.Group ? null : new ParticipantResponse
                    {
                        UserId = c.OtherParticipant?.UserId ?? "",
                        LastReadAt = c.OtherParticipant?.LastReadAt,
                        ProfilePhoto = profilePhoto,
                        PhoneNumber = c.OtherParticipant?.UserName ?? "",
                        Status = c.OtherParticipant?.IsBlocked ?? false ? UserConversationStatus.Blocked : 
                            c.OtherParticipant?.MergedToUserId != null ? UserConversationStatus.Merged :
                            UserConversationStatus.Active,
                        IsBlockedByMe = c.OtherParticipant?.IsBlockedByMe ?? false
                    },
                    LastMessage = c.LastMessage == null ? null : new ChatMessageResponse
                    {
                        Id = c.LastMessage.Id,
                        SenderId = c.LastMessage.SenderId,
                        SenderName = senderName,
                        Body = displayBody,
                        CreatedAt = c.LastMessage.CreatedAt,
                        IsSystemMessage = c.LastMessage.IsSystemMessage,
                        SenderTranslations = c.LastMessage.SenderPersonTranslations?
                            .Select(t => new PersonTranslationResponse
                            {
                                Language = LanguageHelper.FromCode(t.Language),
                                FirstName = t.FirstName,
                                LastName = t.LastName,
                                MiddleName = t.MiddleName
                            }).ToList()
                    },
                    UnreadMessagesCount = c.LastMessage == null
                        ? 0
                        : c.Conversation.Messages.Count(m =>
                            m.SenderId != currentUserId &&
                            (c.UserParticipant == null || 
                              ((c.UserParticipant.LastReadAt != null ? m.CreatedAt > c.UserParticipant.LastReadAt : m.CreatedAt >= c.UserParticipant.JoinedAt) &&
                               (c.UserParticipant.LeftAt == null || m.CreatedAt <= c.UserParticipant.LeftAt)))),
                    IsGroupAdmin = c.IsCurrentUserAdmin,
                    IsLeft = c.UserParticipant?.LeftAt != null,
                    IsBlocked = c.Conversation.Status == ConversationStatus.Blocked,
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
        var search = query.Search?.Trim()?.ToLower();
        if (string.IsNullOrEmpty(search))
            return [];

        var langCode = LanguageHelper.ToCode(query.Language);
        var currentUserId = currentUserService.Id!;
        var isEmployee = currentUserService.IsEmployee();
        var isCustomer = !isEmployee;

        var groups = await context.Conversations
            .AsNoTracking()
            .Where(c =>
                !isEmployee &&
                c.Type == ConversationType.Group &&
                c.Participants.Any(p => p.UserId == currentUserId) &&
                c.Name!.ToLower() == search)
            .Select(c => new
            {
                c.Id,
                c.Type,
                c.Name,
                c.CreatedAt,
                c.CreatedBy,
                c.GroupPhoto,

                LastMessage = c.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => new
                    {
                        m.Id,
                        m.Body,
                        m.CreatedAt,
                        m.IsSystemMessage
                    })
                    .FirstOrDefault(),

                Participant = c.Participants
                    .Where(p => p.UserId == currentUserId)
                    .Select(p => new { p.LeftAt })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var allowedUserIds = context.ConversationParticipants
            .Where(cp =>
                cp.UserId != currentUserId && (
                    cp.Conversation.Type == ConversationType.Support ||
                    (cp.Conversation.Type == ConversationType.Direct &&
                     cp.Conversation.Participants.Any(p => p.UserId == currentUserId))
                ))
            .Select(cp => cp.UserId)
            .Distinct();

        var users = await context.Users
            .AsNoTracking()
            .Where(u =>
                u.Id != currentUserId &&
                u.EmployeeProfile == null &&
                (
                    (u.UserName != null &&
                     (u.UserName.ToLower() == search ||
                      u.UserName.ToLower() == "+" + search)) ||

                    (u.Email != null && u.Email.ToLower() == search) ||

                    u.Person.PersonTranslations.Any(t =>
                        (t.FirstName.Trim().ToLower() + " " +
                         t.LastName.Trim().ToLower()) == search ||

                        (t.LastName.Trim().ToLower() + " " +
                         t.FirstName.Trim().ToLower()) == search)
                )
                && (u.DisableDate == null || allowedUserIds.Contains(u.Id)))
            .Select(u => new
            {
                u.Id,
                u.UserName,
                u.DisableDate,
                u.ProfilePhoto,
                u.Person.MergedToPersonId,
                Translations = u.Person.PersonTranslations,
                IsBlockedByMe = context.UserBlocks.Any(ub =>
                    ub.BlockerId == currentUserId &&
                    ub.BlockedId == u.Id)
            })
            .ToListAsync(cancellationToken);

        var userIds = users.Select(u => u.Id).ToList();

        var directChats = await context.Conversations
            .AsNoTracking()
            .Where(c =>
                c.Type == ConversationType.Direct &&
                c.Participants.Any(p => p.UserId == currentUserId) &&
                c.Participants.Any(p => userIds.Contains(p.UserId)))
            .Select(c => new
            {
                c.Id,
                c.CreatedAt,

                Participants = c.Participants
                    .Select(p => new
                    {
                        p.UserId,
                        p.LastReadAt,
                        p.LeftAt
                    }),

                LastMessage = c.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => new
                    {
                        m.Id,
                        m.Body,
                        m.CreatedAt
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var directChatByUserId = directChats
            .SelectMany(c => c.Participants
                .Where(p => p.UserId != currentUserId)
                .Select(p => new { p.UserId, Chat = c }))
            .ToDictionary(x => x.UserId, x => x.Chat);

        var result = new List<ConversationResponse>();

        foreach (var g in groups)
        {
            result.Add(new ConversationResponse
            {
                Id = g.Id,
                Type = g.Type,
                DisplayName = g.Name,
                CreatedAt = g.CreatedAt,

                GroupPhoto = g.GroupPhoto == null
                    ? null
                    : new FileMetadataResponse
                    {
                        Id = g.GroupPhoto.Id,
                        Filename = g.GroupPhoto.Filename,
                        Path = g.GroupPhoto.Path,
                        CopyPath = $"{fileMetadataUrlHelper.GetFileMetadataCopyPath()}/{g.GroupPhoto.Path}"
                    },

                LastMessage = g.LastMessage == null
                    ? null
                    : new ChatMessageResponse
                    {
                        Id = g.LastMessage.Id,
                        Body = g.LastMessage.Body,
                        CreatedAt = g.LastMessage.CreatedAt,
                        IsSystemMessage = g.LastMessage.IsSystemMessage
                    },

                IsGroupAdmin = g.CreatedBy == currentUserId,
                IsLeft = g.Participant?.LeftAt != null
            });
        }

        foreach (var u in users)
        {
            directChatByUserId.TryGetValue(u.Id, out var chat);

            var displayName =
                u.Translations
                    .Where(t => t.Language == langCode)
                    .Select(t => t.FirstName + " " + t.LastName)
                    .FirstOrDefault()
                ?? u.Translations
                    .Select(t => t.FirstName + " " + t.LastName)
                    .FirstOrDefault()
                ?? u.UserName
                ?? "Unknown";

            var meParticipant = chat?.Participants
                .FirstOrDefault(p => p.UserId == currentUserId);

            result.Add(new ConversationResponse
            {
                Id = chat?.Id ?? Guid.Empty,
                Type = ConversationType.Direct,
                DisplayName = displayName,
                DisplayNameTranslations = u.Translations
                            .Select(t => new PersonTranslationResponse
                            {
                                Language = LanguageHelper.FromCode(t.Language),
                                FirstName = t.FirstName,
                                LastName = t.LastName,
                                MiddleName = t.MiddleName
                            }).ToList(),
                CreatedAt = chat?.CreatedAt ?? DateTimeOffset.UtcNow,

                Participant = new ParticipantResponse
                {
                    UserId = u.Id,
                    PhoneNumber = u.UserName!,
                    Status = u.DisableDate != null
                        ? UserConversationStatus.Blocked
                        : u.MergedToPersonId != null
                            ? UserConversationStatus.Merged
                            : UserConversationStatus.Active,
                    LastReadAt = meParticipant?.LastReadAt,
                    IsBlockedByMe = u.IsBlockedByMe
                },

                LastMessage = chat?.LastMessage == null
                    ? null
                    : new ChatMessageResponse
                    {
                        Id = chat.LastMessage.Id,
                        Body = chat.LastMessage.Body,
                        CreatedAt = chat.LastMessage.CreatedAt
                    },

                IsLeft = meParticipant?.LeftAt != null
            });
        }

        await HydrateSystemMessagesAsync(
            result.Where(c => c.LastMessage != null)
                  .Select(c => c.LastMessage!),
            langCode,
            isCustomer,
            cancellationToken);

        return result
            .OrderByDescending(c => c.LastMessage?.CreatedAt ?? DateTimeOffset.MinValue)
            .ThenBy(c => c.DisplayName)
            .ToList();
    }

    private static List<PersonTranslationResponse> GetEmployeeTranslations(EmployeeProfile employee)
    {
        return new List<PersonTranslationResponse>
        {
            new PersonTranslationResponse { Language = Language.Hy, FirstName = employee.FirstName, LastName = employee.LastName },
            new PersonTranslationResponse { Language = Language.Ru, FirstName = employee.FirstName, LastName = employee.LastName },
            new PersonTranslationResponse { Language = Language.En, FirstName = employee.FirstName, LastName = employee.LastName }
        };
    }
    public async Task<PaginatedList<EmployeeGroupConversationResponse>> GetGroupConversationsForEmployeeAsync(
        GetGroupConversationsQuery request,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(request.Language ?? Language.Hy);
        var currentUserId = currentUserService.Id;
        var search = request.Search?.Trim()?.ToLower();

        var query = context.Conversations
             .AsNoTracking()
             .Where(c => c.Type == ConversationType.Group);

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(c => c.Name!.ToLower().Contains(search));
        }

        var paginatedResult = await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new EmployeeGroupConversationResponse
            {
                Id = c.Id,
                Name = c.Name,
                CreatedAt = c.CreatedAt,
                Status = c.Status,
                IsBlocked = c.Status == ConversationStatus.Blocked,
                GroupPhoto = c.GroupPhoto != null ? new FileMetadataResponse
                {
                    Id = c.GroupPhoto.Id,
                    Filename = c.GroupPhoto.Filename,
                    Path = c.GroupPhoto.Path,
                    Extenstion = c.GroupPhoto.Extenstion,
                    FileSize = c.GroupPhoto.FileSize
                } : null,
                MembersCount = c.Participants.Count()
            })
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        foreach (var item in paginatedResult.Items)
        {
            if (item.GroupPhoto != null)
            {
                item.GroupPhoto.CopyPath = $"{copyPath}/{item.GroupPhoto.Path}";
            }
        }

        return paginatedResult;
    }
}
