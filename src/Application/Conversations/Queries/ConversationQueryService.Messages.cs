using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationQueryService
{
    public async Task<PaginatedList<ChatMessageResponse>> GetMessagesAsync(
        GetMessagesQuery request, 
        CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id;
        var langCode = LanguageHelper.ToCode(request.Language);

        if (request.ConversationId == null || request.ConversationId == Guid.Empty)
        {
            return new PaginatedList<ChatMessageResponse>(new List<ChatMessageResponse>(), 0, request.PageNumber, request.PageSize);
        }

        var conversation = await context.Conversations
            .AsNoTracking()
            .Select(c => new { c.Id, c.Type })
            .FirstOrDefaultAsync(c => c.Id == request.ConversationId, cancellationToken);

        if (conversation == null)
        {
          throw new NotFoundException(nameof(Conversation), request.ConversationId);
        }

        var participant = await context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == request.ConversationId && p.UserId == currentUserId, cancellationToken);

        var isEmployee = currentUserService.IsEmployee();
        if (isEmployee)
        {
            if (conversation.Type != ConversationType.Support)
            {
                throw new UnauthorizedAccessException();
            }
        }
        else if (participant == null)
        {
            throw new UnauthorizedAccessException();
        }

        var isSupport = conversation.Type == ConversationType.Support;
        var isCustomer = !isEmployee;

        var search = request.Search?.Trim()?.ToLower();
        var leftAt = participant?.LeftAt;

        var query = from m in context.ChatMessages
                    join u in context.Users on m.SenderId equals u.Id
                    join ur in context.AspNetUserRoles on u.Id equals ur.UserId into userRoles
                    from ur in userRoles.DefaultIfEmpty()
                    join r in context.AspNetRoles on ur.RoleId equals r.Id into roles
                    from r in roles.DefaultIfEmpty()
                    where m.ConversationId == request.ConversationId
                          && (string.IsNullOrEmpty(search) || m.Body.ToLower().Contains(search))
                          && (leftAt == null || m.CreatedAt <= leftAt.Value)
                    orderby m.CreatedAt descending
                    select new 
                    {
                        m.Id,
                        m.SenderId,
                        SenderEmployeeFirstName = u.EmployeeProfile != null ? u.EmployeeProfile!.FirstName : null,
                        SenderEmployeeLastName = u.EmployeeProfile != null ? u.EmployeeProfile!.LastName : null,
                        SenderUserName = u.UserName,
                        SenderPersonTranslations = u.Person != null ? u.Person.PersonTranslations.Select(t => new 
                        {
                            t.FirstName,
                            t.LastName,
                            t.MiddleName,
                            t.Language
                        }).ToList() : null,
                        m.Body,
                        m.CreatedAt,
                        IsEmployee = u.EmployeeProfile != null
                                     || r.Name == Roles.SuperAdmin,
                        m.IsSystemMessage,
                        SenderAvatarPhoto = u.ProfilePhoto != null ? new 
                        {
                            u.ProfilePhoto!.Id,
                            u.ProfilePhoto!.Filename,
                            u.ProfilePhoto!.Path,
                            u.ProfilePhoto!.Extenstion,
                            u.ProfilePhoto!.FileSize
                        } : null
                    };

        var paginatedData = await query.PaginatedListAsync(
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var projectedItems = paginatedData.Items.Select(m => {
            string? senderName = (isCustomer && isSupport && m.SenderEmployeeFirstName != null)
                ? null
                : m.SenderEmployeeFirstName != null
                    ? m.SenderEmployeeFirstName + " " + m.SenderEmployeeLastName
                    : m.SenderPersonTranslations != null && m.SenderPersonTranslations.Any()
                        ? m.SenderPersonTranslations
                            .Where(t => t.Language == langCode)
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                          ?? m.SenderPersonTranslations
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                        : m.SenderUserName ?? "Unknown";

            var senderTranslations = m.SenderPersonTranslations?.Select(t => new PersonTranslationResponse
            {
                FirstName = t.FirstName,
                LastName = t.LastName,
                MiddleName = t.MiddleName,
                Language = LanguageHelper.FromCode(t.Language)
            }).ToList();

            return new ChatMessageResponse
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName = senderName,
                SenderTranslations = senderTranslations,
                Body = m.Body,
                CreatedAt = m.CreatedAt,
                IsEmployee = m.IsEmployee,
                IsSystemMessage = m.IsSystemMessage,
                SenderAvatarPhoto = (conversation.Type == ConversationType.Group && !m.IsSystemMessage && m.SenderAvatarPhoto != null)
                    ? new FileMetadataResponse
                    {
                        Id = m.SenderAvatarPhoto.Id,
                        Filename = m.SenderAvatarPhoto.Filename,
                        Path = m.SenderAvatarPhoto.Path,
                        Extenstion = m.SenderAvatarPhoto.Extenstion,
                        FileSize = m.SenderAvatarPhoto.FileSize,
                        CopyPath = $"{fileMetadataUrlHelper.GetFileMetadataCopyPath()}/{m.SenderAvatarPhoto.Path}"
                    }
                    : null
            };
        }).ToList();

        var paginatedMessages = new PaginatedList<ChatMessageResponse>(
            projectedItems, 
            paginatedData.TotalCount, 
            paginatedData.PageNumber, 
            paginatedData.TotalPages);

        await HydrateSystemMessagesAsync(paginatedMessages.Items, langCode, isCustomer, cancellationToken);

        if (participant != null && participant.LeftAt == null)
        {
            var hasUnread = await context.ChatMessages
                .AnyAsync(m => m.ConversationId == request.ConversationId
                               && m.SenderId != currentUserId
                               && (participant.LastReadAt != null 
                                   ? m.CreatedAt > participant.LastReadAt 
                                   : m.CreatedAt >= participant.JoinedAt),
                    cancellationToken);

            if (hasUnread)
            {
                participant.LastReadAt = DateTimeOffset.UtcNow;
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        return paginatedMessages;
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
            .Select(m => new 
            {
                m.Id,
                m.SenderId,
                SenderEmployeeFirstName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.FirstName : null,
                SenderEmployeeLastName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.LastName : null,
                SenderUserName = m.Sender.UserName,
                SenderPersonTranslations = m.Sender.Person != null ? m.Sender.Person.PersonTranslations.Select(t => new 
                {
                    t.FirstName,
                    t.LastName,
                    t.MiddleName,
                    t.Language
                }).ToList() : null,
                m.Body,
                m.CreatedAt,
                m.ConversationId,
                IsEmployee = isEmployee
            });

        var paginatedData = await query.PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
        var langCode = LanguageHelper.ToCode(request.Language);

        var projectedItems = paginatedData.Items.Select(m => {
            string? senderName = (!isEmployee && m.SenderEmployeeFirstName != null)
                ? null
                : m.SenderEmployeeFirstName != null
                    ? m.SenderEmployeeFirstName + " " + m.SenderEmployeeLastName
                    : m.SenderPersonTranslations != null && m.SenderPersonTranslations.Any()
                        ? m.SenderPersonTranslations
                            .Where(t => t.Language == langCode)
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                          ?? m.SenderPersonTranslations
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                        : m.SenderUserName ?? "Unknown";

            var senderTranslations = m.SenderPersonTranslations?.Select(t => new PersonTranslationResponse
            {
                FirstName = t.FirstName,
                LastName = t.LastName,
                MiddleName = t.MiddleName,
                Language = LanguageHelper.FromCode(t.Language)
            }).ToList();

            return new ChatMessageResponse
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName = senderName,
                SenderTranslations = senderTranslations,
                Body = m.Body,
                CreatedAt = m.CreatedAt,
                ConversationId = m.ConversationId,
                IsEmployee = m.IsEmployee
            };
        }).ToList();

        var pagedMessages = new PaginatedList<ChatMessageResponse>(
            projectedItems, 
            paginatedData.TotalCount, 
            paginatedData.PageNumber, 
            paginatedData.TotalPages);
        var isCustomer = !isEmployee;
        await HydrateSystemMessagesAsync(pagedMessages.Items, langCode, isCustomer, cancellationToken);
        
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
            .Where(p => p.UserId == userId && (!isEmployee || p.Conversation.Type == ConversationType.Support))
            .SelectMany(p => p.Conversation.Messages
                .Where(m => m.SenderId != userId && (p.LastReadAt != null ? m.CreatedAt > p.LastReadAt : m.CreatedAt >= p.JoinedAt)))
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
}
