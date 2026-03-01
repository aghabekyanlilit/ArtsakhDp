using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationService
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
                    .Where(p => p.UserId != currentUserId)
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
                UserLastReadAt = c.Participants
                    .Where(p => p.UserId == currentUserId)
                    .Select(p => p.LastReadAt)
                    .FirstOrDefault(),
                IsCurrentUserAdmin = c.CreatedBy == currentUserId
            })
            .ToListAsync(cancellationToken);

        var projected = conversations
            .Select(c =>
            {
                string? displayName = c.Conversation.Type == ConversationType.Group
                    ? c.Conversation.Name
                    : c.OtherParticipant?.EmployeeProfile != null
                        ? $"{c.OtherParticipant.EmployeeProfile.FirstName} {c.OtherParticipant.EmployeeProfile.LastName}"
                        : c.OtherParticipant?.Translations
                            .Where(t => t.Language == langCode)
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                          ?? c.OtherParticipant?.Translations
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                          ?? c.OtherParticipant?.UserName;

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
                    if (c.LastMessage.IsSystemMessage)
                    {
                        displayBody = LocalizeSystemMessage(c.LastMessage.Body, langCode);
                    }

                    senderName = c.LastMessage.SenderEmployeeFirstName != null
                      ? c.LastMessage.SenderEmployeeFirstName + " " + c.LastMessage.SenderEmployeeLastName
                      : c.LastMessage.SenderPersonTranslations != null && c.LastMessage.SenderPersonTranslations.Any()
                          ? c.LastMessage.SenderPersonTranslations
                              .Where(t => t.Language == langCode)
                              .Select(t => t.FirstName + " " + t.LastName)
                              .FirstOrDefault()
                            ?? c.LastMessage.SenderPersonTranslations
                              .Select(t => t.FirstName + " " + t.LastName)
                              .FirstOrDefault()
                          : c.LastMessage.SenderUserName ?? "Unknown";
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
                        Status = c.OtherParticipant?.IsBlocked ?? false ? UserConversationStatus.Blocked : UserConversationStatus.Active,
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
                            m.CreatedAt > (c.UserLastReadAt ?? DateTimeOffset.MinValue)),
                    IsGroupAdmin = c.IsCurrentUserAdmin
                };
            })
            .OrderByDescending(c => c.LastMessage?.CreatedAt ?? c.CreatedAt)
            .ToList();

        return new PaginatedList<ConversationResponse>(projected, totalCount, request.PageNumber, request.PageSize);
    }

    public async Task<PaginatedList<ChatMessageResponse>> GetMessagesAsync(
        GetMessagesQuery request, 
        CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id;
        var langCode = LanguageHelper.ToCode(request.Language);

        if (!currentUserService.IsEmployee())
        {
            var isParticipant = await context.ConversationParticipants
                .AnyAsync(p => p.ConversationId == request.ConversationId && p.UserId == currentUserId, cancellationToken);

            if (!isParticipant)
                throw new UnauthorizedAccessException();
        }

        var search = request.Search?.Trim()?.ToLower();

        var query = from m in context.ChatMessages
                    join u in context.Users on m.SenderId equals u.Id
                    join ur in context.AspNetUserRoles on u.Id equals ur.UserId into userRoles
                    from ur in userRoles.DefaultIfEmpty()
                    join r in context.AspNetRoles on ur.RoleId equals r.Id into roles
                    from r in roles.DefaultIfEmpty()
                    where m.ConversationId == request.ConversationId
                          && (string.IsNullOrEmpty(search) || m.Body.ToLower().Contains(search))
                    orderby m.CreatedAt descending
                    select new ChatMessageResponse
                    {
                        Id = m.Id,
                        SenderId = m.SenderId,
                        SenderName = u.EmployeeProfile != null
                            ? u.EmployeeProfile!.FirstName + " " + u.EmployeeProfile!.LastName
                            : u.Person != null
                                ? u.Person.PersonTranslations
                                    .Where(t => t.Language == langCode)
                                    .Select(t => t.FirstName + " " + t.LastName)
                                    .FirstOrDefault()
                                  ?? u.Person.PersonTranslations
                                    .Select(t => t.FirstName + " " + t.LastName)
                                    .FirstOrDefault()
                                : u.UserName ?? "Unknown",
                        Body = m.Body,
                        CreatedAt = m.CreatedAt,
                        IsEmployee = u.EmployeeProfile != null
                                     || r.Name == Roles.SuperAdmin,
                        IsSystemMessage = m.IsSystemMessage
                    };

        var paginatedMessages = await query.PaginatedListAsync(
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var participant = await context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == request.ConversationId && p.UserId == currentUserId, cancellationToken);

        if (participant != null)
        {
            var lastRead = participant.LastReadAt ?? DateTimeOffset.MinValue;
            var hasUnread = await context.ChatMessages
                .AnyAsync(m => m.ConversationId == request.ConversationId
                               && m.SenderId != currentUserId
                               && m.CreatedAt > lastRead,
                    cancellationToken);

            if (hasUnread)
            {
                participant.LastReadAt = DateTimeOffset.UtcNow;
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        return paginatedMessages;
    }

    public async Task<List<ConversationResponse>> GetConversationsAsync(
        GetConversationQuery query,
        CancellationToken cancellationToken)
    {
        //TODO: pagination
        var search = query.Search?.Trim()?.ToLower() ?? "";
        var langCode = LanguageHelper.ToCode(query.Language);
        var currentUserId = currentUserService.Id!;

        var existingGroups = await context.Conversations
            .AsNoTracking()
            .Include(c => c.GroupPhoto)
            .Include(c => c.Participants)
            .Include(c => c.Messages.OrderByDescending(m => m.CreatedAt).Take(1))
            .Where(c => c.Type == ConversationType.Group &&
                        c.Participants.Any(p => p.UserId == currentUserId) &&
                        (string.IsNullOrEmpty(search) || c.Name!.ToLower().Contains(search)))
            .ToListAsync(cancellationToken);

        var users = await context.Users
            .AsNoTracking()
            .Where(u => u.Id != currentUserId && (
                string.IsNullOrEmpty(search) ||
                u.UserName!.Contains(search) ||
                u.Person.PersonTranslations.Any(t =>
                    t.FirstName.ToLower().Contains(search) ||
                    t.LastName.ToLower().Contains(search)) ||
                (u.EmployeeProfile != null && (
                    u.EmployeeProfile.FirstName.ToLower().Contains(search) ||
                    u.EmployeeProfile.LastName.ToLower().Contains(search)))
            ))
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
                    Body = lastMsg.IsSystemMessage ? LocalizeSystemMessage(lastMsg.Body, langCode) : lastMsg.Body,
                    CreatedAt = lastMsg.CreatedAt,
                    IsSystemMessage = lastMsg.IsSystemMessage
                },
                IsGroupAdmin = group.CreatedBy == currentUserId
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
                }
            });
        }

        return result
            .OrderByDescending(c => c.LastMessage?.CreatedAt ?? DateTimeOffset.MinValue)
            .ThenBy(c => c.DisplayName)
            .ToList();
    }

    public async Task<PaginatedList<ChatMessageResponse>> GetAllSupportMessages(
        GetSupportMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id;
        var isEmployee = currentUserService.IsEmployee();

        var query = context.ChatMessages
            .AsNoTracking()
            .Where(m =>
                m.Conversation.Type == ConversationType.Support &&
                m.Conversation.Participants.Any(p => p.UserId == currentUserId)
            )
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new ChatMessageResponse
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName = m.Sender.EmployeeProfile != null
                    ? m.Sender.EmployeeProfile.FirstName + " " + m.Sender.EmployeeProfile.LastName
                    : m.Sender.Person != null
                        ? m.Sender.Person.PersonTranslations
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                        : m.Sender.UserName ?? "Unknown",
                Body = m.Body,
                CreatedAt = m.CreatedAt,
                ConversationId = m.ConversationId,
                IsEmployee = isEmployee
            });

        var pagedMessages = await query.PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);

        var conversationIds = pagedMessages.Items.Select(m => m.ConversationId).Distinct().ToList();
        var trackedConversations = await context.ConversationParticipants
            .Where(p => conversationIds.Contains(p.ConversationId) && p.UserId == currentUserId)
            .ToListAsync(cancellationToken);

        foreach (var participant in trackedConversations)
        {
            participant.LastReadAt = DateTimeOffset.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);

        return pagedMessages;
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken ct)
    {
        var userId = currentUserService.Id!;
        var isEmployee = currentUserService.IsEmployee();

        var personalUnreadCount = await context.ConversationParticipants
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .SelectMany(p => p.Conversation.Messages
                .Where(m => m.SenderId != userId && m.CreatedAt > (p.LastReadAt ?? DateTimeOffset.MinValue)))
            .CountAsync(ct);

        if (!isEmployee)
        {
            return personalUnreadCount;
        }

        // 2. For Employees: Add unread messages from Support chats that NO employee has joined yet.
        var globalSupportUnreadCount = await context.ChatMessages
            .AsNoTracking()
            .Where(m => m.Conversation.Type == ConversationType.Support &&
                        m.SenderId != userId &&
                        !m.Conversation.Participants.Any(p => p.UserId == userId))
            .CountAsync(ct);

        return personalUnreadCount + globalSupportUnreadCount;
    }

    public async Task<Guid?> GetUserSupportConversationIdAsync(CancellationToken cancellationToken)
    {
        var userId = currentUserService.Id!;
        if (string.IsNullOrEmpty(userId))
            throw new InvalidOperationException("User is not authenticated.");

        var conversationId = await context.Conversations
            .AsNoTracking()
            .Where(c =>
                c.Type == ConversationType.Support &&
                c.Participants.Any(p => p.UserId == userId))
            .Select(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return conversationId == Guid.Empty ? null : conversationId;
    }

    public async Task<PaginatedList<GroupParticipantResponse>> GetGroupParticipantsAsync(
        GetGroupParticipantsQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);

        var baseQuery = context.ConversationParticipants
            .AsNoTracking()
            .Where(p => p.ConversationId == query.ConversationId)
            .Select(p => new { User = p.User, IsAdmin = p.Conversation.CreatedBy == p.UserId });

        var pagedUsers = await baseQuery.PaginatedListAsync(
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        var projectedItems = pagedUsers.Items.Select(item =>
        {
            var user = item.User;
            var isAdmin = item.IsAdmin;
            var fullName = user.EmployeeProfile != null
                ? $"{user.EmployeeProfile.FirstName} {user.EmployeeProfile.LastName}"
                : user.Person?.PersonTranslations?
                      .Where(t => t.Language == langCode)
                      .Select(t => $"{t.FirstName} {t.LastName}")
                      .FirstOrDefault()
                  ?? user.Person?.PersonTranslations?
                      .Select(t => $"{t.FirstName} {t.LastName}")
                      .FirstOrDefault()
                  ?? user.UserName
                  ?? "Unknown";

            FileMetadataResponse? profilePhoto = null;
            if (user.ProfilePhoto != null)
            {
                var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                profilePhoto = new FileMetadataResponse
                {
                    Id = user.ProfilePhoto.Id,
                    Filename = user.ProfilePhoto.Filename,
                    Path = user.ProfilePhoto.Path,
                    FileSize = user.ProfilePhoto.FileSize,
                    Extenstion = user.ProfilePhoto.Extenstion,
                    CopyPath = $"{copyPath}/{user.ProfilePhoto.Path}"
                };
            }

            return new GroupParticipantResponse
            {
                UserId = user.Id,
                FullName = fullName,
                PhoneNumber = user.UserName!,
                ProfilePhoto = profilePhoto,
                IsAdmin = isAdmin
            };
        }).OrderBy(m => m.FullName).ToList();

        return new PaginatedList<GroupParticipantResponse>(
            projectedItems,
            pagedUsers.TotalCount,
            query.PageNumber,
            query.PageSize);
    }

    public async Task<List<string>> GetParticipantUserIdsAsync(Guid conversationId)
    {
        return await context.Conversations
            .AsNoTracking()
            .Where(c => c.Id == conversationId)
            .SelectMany(c => c.Participants)
            .Select(p => p.UserId)
            .ToListAsync();
    }

    public async Task<PaginatedList<GroupParticipantResponse>> SearchPeopleAsync(
        SearchPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id;
        var langCode = LanguageHelper.ToCode(query.Language);
        var search = query.Search?.Trim()?.ToLower() ?? "";

        var baseQuery = context.Users
            .AsNoTracking()
            .Include(u => u.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(u => u.ProfilePhoto)
            .Where(u => u.Id != currentUserId && u.EmployeeProfile == null && (
                string.IsNullOrEmpty(search) || 
                u.UserName!.Contains(search) ||
                u.Person.PersonTranslations.Any(t =>
                    t.FirstName.ToLower().Contains(search) ||
                    t.LastName.ToLower().Contains(search))
            ));

        var pagedUsers = await baseQuery.PaginatedListAsync(
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        var projectedItems = pagedUsers.Items.Select(user =>
        {
            var fullName = user.Person?.PersonTranslations?
                      .Where(t => t.Language == langCode)
                      .Select(t => $"{t.FirstName} {t.LastName}")
                      .FirstOrDefault()
                  ?? user.Person?.PersonTranslations?
                      .Select(t => $"{t.FirstName} {t.LastName}")
                      .FirstOrDefault()
                  ?? user.UserName
                  ?? "Unknown";

            FileMetadataResponse? profilePhoto = null;
            if (user.ProfilePhoto != null)
            {
                var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                profilePhoto = new FileMetadataResponse
                {
                    Id = user.ProfilePhoto.Id,
                    Filename = user.ProfilePhoto.Filename,
                    Path = user.ProfilePhoto.Path,
                    FileSize = user.ProfilePhoto.FileSize,
                    Extenstion = user.ProfilePhoto.Extenstion,
                    CopyPath = $"{copyPath}/{user.ProfilePhoto.Path}"
                };
            }

            return new GroupParticipantResponse
            {
                UserId = user.Id,
                FullName = fullName,
                PhoneNumber = user.UserName!,
                ProfilePhoto = profilePhoto,
                IsBlockedByMe = context.UserBlocks.Any(ub => ub.BlockerId == currentUserId && ub.BlockedId == user.Id)
            };
        }).OrderBy(m => m.FullName).ToList();

        return new PaginatedList<GroupParticipantResponse>(
            projectedItems,
            pagedUsers.TotalCount,
            query.PageNumber,
            query.PageSize);
    }
}
