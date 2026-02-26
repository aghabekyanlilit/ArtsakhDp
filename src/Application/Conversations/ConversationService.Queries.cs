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

        var conversationIdsQuery = context.Conversations
             .AsNoTracking()
             .Where(c => c.Type == ConversationType.Support)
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

        var superAdminRoleId = await context.AspNetRoles
            .Where(r => r.Name == Roles.SuperAdmin)
            .Select(r => r.Id)
            .SingleAsync(cancellationToken);

        var superAdminIds = await context.AspNetUserRoles
            .Where(ur => ur.RoleId == superAdminRoleId)
            .Select(ur => ur.UserId)
            .ToListAsync(cancellationToken);

        var conversations = await context.Conversations
            .AsNoTracking()
            .Include(c => c.Messages)
            .Where(c => pagedConversationIds.Contains(c.Id))
            .Select(c => new
            {
                Conversation = c,
                LastMessage = c.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => new
                    {
                        m.Id,
                        m.SenderId,
                        SenderUserName = m.Sender.UserName,
                        SenderEmployeeFirstName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.FirstName : null,
                        SenderEmployeeLastName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.LastName : null,
                        SenderPersonTranslations = m.Sender.Person.PersonTranslations,
                        m.Body,
                        m.CreatedAt
                    })
                    .FirstOrDefault(),
                Participant = c.Participants
                    .Where(p => p.UserId != currentUserId && p.User.EmployeeProfile == null
                    && !superAdminIds.Contains(p.UserId))
                    .Select(p => new
                    {
                        p.UserId,
                        Translations = p.User.Person.PersonTranslations,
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
                        MergedToUserId = p.User.Person.MergedToPersonId,
                    })
                    .FirstOrDefault(),
                UserLastReadAt = c.Participants
                    .Where(p => p.UserId == currentUserId)
                    .Select(p => p.LastReadAt)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var projected = conversations
            .Select(c =>
            {
                var participantName = c.Participant?.Translations
                    .Where(t => t.Language == langCode)
                    .Select(t => t.FirstName + " " + t.LastName)
                    .FirstOrDefault()
                    ?? c.Participant?.Translations
                        .Select(t => t.FirstName + " " + t.LastName)
                        .FirstOrDefault();

                FileMetadataResponse? profilePhoto = null;
                if (c.Participant?.ProfilePhoto != null)
                {
                    var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                    profilePhoto = new FileMetadataResponse
                    {
                        Id = c.Participant.ProfilePhoto.Id,
                        Filename = c.Participant.ProfilePhoto.Filename,
                        Path = c.Participant.ProfilePhoto.Path,
                        FileSize = c.Participant.ProfilePhoto.FileSize,
                        Extenstion = c.Participant.ProfilePhoto.Extenstion,
                        CopyPath = $"{copyPath}/{c.Participant.ProfilePhoto.Path}"
                    };
                }

                string? senderName = null;
                if (c.LastMessage != null)
                {
                    senderName = c.LastMessage?.SenderEmployeeFirstName != null
                      ? c.LastMessage.SenderEmployeeFirstName + " " + c.LastMessage.SenderEmployeeLastName
                      : c.LastMessage?.SenderPersonTranslations != null && c.LastMessage.SenderPersonTranslations.Any()
                          ? c.LastMessage.SenderPersonTranslations
                              .Where(t => t.Language == langCode)
                              .Select(t => t.FirstName + " " + t.LastName)
                              .FirstOrDefault()
                            ?? c.LastMessage.SenderPersonTranslations
                              .Select(t => t.FirstName + " " + t.LastName)
                              .FirstOrDefault()
                          : c.LastMessage?.SenderUserName ?? "Unknown";
                }

                return new ConversationResponse
                {
                    Id = c.Conversation.Id,
                    Type = c.Conversation.Type,
                    CreatedAt = c.Conversation.CreatedAt,
                    Participant = c.Participant == null ? null : new ParticipantResponse
                    {
                        UserId = c.Participant.UserId,
                        DisplayName = participantName,
                        LastReadAt = c.Participant.LastReadAt,
                        ProfilePhoto = profilePhoto,
                        PhoneNumber = c.Participant.UserName!,
                        Status = c.Participant.IsBlocked
                            ? UserConversationStatus.Blocked
                            : c.Participant.MergedToUserId != null
                                ? UserConversationStatus.Merged
                                : UserConversationStatus.Active
                    },
                    LastMessage = c.LastMessage == null ? null : new ChatMessageResponse
                    {
                        Id = c.LastMessage.Id,
                        SenderId = c.LastMessage.SenderId,
                        SenderName = senderName,
                        Body = c.LastMessage.Body,
                        CreatedAt = c.LastMessage.CreatedAt
                    },
                    UnreadMessagesCount = c.LastMessage == null || c.UserLastReadAt == null
                        ? 0
                        : c.Conversation.Messages.Count(m =>
                        m.SenderId != currentUserService.Id &&
                        m.CreatedAt > c.UserLastReadAt)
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

        var query = from m in context.ChatMessages
                    join u in context.Users on m.SenderId equals u.Id
                    join ur in context.AspNetUserRoles on u.Id equals ur.UserId into userRoles
                    from ur in userRoles.DefaultIfEmpty()
                    join r in context.AspNetRoles on ur.RoleId equals r.Id into roles
                    from r in roles.DefaultIfEmpty()
                    where m.ConversationId == request.ConversationId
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
                                     || r.Name == Roles.SuperAdmin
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
        var search = query.Search?.Trim() ?? "";
        var searchLower = search?.ToLower();

        var langCode = LanguageHelper.ToCode(query.Language);
        var currentUserId = currentUserService.Id!;

        var conversations = await context.Conversations
            .AsNoTracking()
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                    .ThenInclude(u => u.Person)
                        .ThenInclude(p => p.PersonTranslations)
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                    .ThenInclude(u => u.EmployeeProfile)
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                    .ThenInclude(u => u.ProfilePhoto)
            .Include(c => c.Messages)
                .ThenInclude(m => m.Sender)
                    .ThenInclude(s => s.Person)
                        .ThenInclude(p => p.PersonTranslations)
            .Where(c =>
                c.Type == ConversationType.Support &&
                c.Participants.Any(p => p.UserId != currentUserId) &&
                (string.IsNullOrEmpty(searchLower) ||
                    c.Participants.Any(p =>
                        p.User.Person.PersonTranslations.Any(t =>
                            t.FirstName.ToLower().Contains(searchLower) ||
                            t.LastName.ToLower().Contains(searchLower)
                        )
                    )
                )
            )
            .ToListAsync(cancellationToken);

        var result = new List<ConversationResponse>();

        foreach (var conversation in conversations)
        {
            var participant = conversation.Participants.First(p => p.UserId != currentUserId);
            var participantUser = participant.User;

            string participantName = participantUser.EmployeeProfile != null
                ? $"{participantUser.EmployeeProfile.FirstName} {participantUser.EmployeeProfile.LastName}"
                : participantUser.Person?.PersonTranslations
                    .Where(t => t.Language == langCode)
                    .Select(t => $"{t.FirstName} {t.LastName}")
                    .FirstOrDefault()
                  ?? participantUser.Person?.PersonTranslations
                    .Select(t => $"{t.FirstName} {t.LastName}")
                    .FirstOrDefault()
                  ?? participantUser.UserName
                  ?? "Unknown";

            var lastMessageEntity = conversation.Messages
                .OrderByDescending(m => m.CreatedAt)
                .FirstOrDefault();

            ChatMessageResponse? lastMessage = null;
            if (lastMessageEntity != null)
            {
                string senderName = lastMessageEntity.Sender.EmployeeProfile != null
                    ? $"{lastMessageEntity.Sender.EmployeeProfile.FirstName} {lastMessageEntity.Sender.EmployeeProfile.LastName}"
                    : lastMessageEntity.Sender.Person?.PersonTranslations
                        .Where(t => t.Language == langCode)
                        .Select(t => $"{t.FirstName} {t.LastName}")
                        .FirstOrDefault()
                      ?? lastMessageEntity.Sender.Person?.PersonTranslations
                        .Select(t => $"{t.FirstName} {t.LastName}")
                        .FirstOrDefault()
                      ?? lastMessageEntity.Sender.UserName
                      ?? "Unknown";

                lastMessage = new ChatMessageResponse
                {
                    Id = lastMessageEntity.Id,
                    SenderId = lastMessageEntity.SenderId,
                    SenderName = senderName,
                    Body = lastMessageEntity.Body,
                    CreatedAt = lastMessageEntity.CreatedAt
                };
            }

            FileMetadataResponse? profilePhoto = null;
            if (participantUser.EmployeeProfile == null && participantUser.ProfilePhoto != null)
            {
                var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

                profilePhoto = new FileMetadataResponse
                {
                    Id = participantUser.ProfilePhoto.Id,
                    Filename = participantUser.ProfilePhoto.Filename,
                    Path = participantUser.ProfilePhoto.Path,
                    FileSize = participantUser.ProfilePhoto.FileSize,
                    Extenstion = participantUser.ProfilePhoto.Extenstion,
                    CopyPath = $"{copyPath}/{participantUser.ProfilePhoto.Path}"
                };
            }

            UserConversationStatus status =
                participantUser.DisableDate.HasValue
                    ? UserConversationStatus.Blocked
                    : participantUser.Person!.MergedToPersonId != null
                        ? UserConversationStatus.Merged
                        : UserConversationStatus.Active;

            result.Add(new ConversationResponse
            {
                Id = conversation.Id,
                Type = conversation.Type,
                CreatedAt = conversation.CreatedAt,
                Participant = new ParticipantResponse
                {
                    UserId = participant.UserId,
                    DisplayName = participantName,
                    PhoneNumber = participantUser.UserName!,
                    LastReadAt = participant.LastReadAt,
                    ProfilePhoto = profilePhoto,
                    Status = status
                },
                LastMessage = lastMessage
            });
        }

        return result.OrderByDescending(c => c.LastMessage?.CreatedAt ?? c.CreatedAt).ToList();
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

        var participantConversationIds = context.ConversationParticipants
            .Where(p => p.UserId == userId)
            .Select(p => p.ConversationId);

        if (!isEmployee)
        {
            return await context.ChatMessages
                .Where(m =>
                    participantConversationIds.Contains(m.ConversationId) &&
                    m.SenderId != userId &&
                    m.CreatedAt >
                        context.ConversationParticipants
                            .Where(p =>
                                p.UserId == userId &&
                                p.ConversationId == m.ConversationId)
                            .Select(p => p.LastReadAt ?? DateTimeOffset.MinValue)
                            .FirstOrDefault()
                )
                .CountAsync(ct);
        }

        return await context.ChatMessages
            .Where(m =>
                m.SenderId != userId &&
                m.Conversation.Type == ConversationType.Support &&
                (
                    !participantConversationIds.Contains(m.ConversationId)

                    || m.CreatedAt >
                       context.ConversationParticipants
                           .Where(p =>
                               p.UserId == userId &&
                               p.ConversationId == m.ConversationId)
                           .Select(p => p.LastReadAt ?? DateTimeOffset.MinValue)
                           .FirstOrDefault()
                )
            )
            .CountAsync(ct);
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

    public async Task<List<string>> GetParticipantUserIdsAsync(Guid conversationId)
    {
        return await context.Conversations
            .AsNoTracking()
            .Where(c => c.Id == conversationId)
            .SelectMany(c => c.Participants)
            .Select(p => p.UserId)
            .ToListAsync();
    }
}
