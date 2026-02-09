using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Azure.Core;
using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application.Conversations;

public class ConversationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IHubContext<HubService> hubContext,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IActionHistoryService actionHistoryService) : IConversationService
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
                        } : null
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
                        PhoneNumber = c.Participant.UserName!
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

    public async Task<PaginatedList<ChatMessageResponse>> GetMessagesAsync(GetMessagesQuery request, CancellationToken cancellationToken)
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

    public async Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id!;
        var currentUser = await context.Users
            .FirstOrDefaultAsync(u => u.Id == currentUserId, cancellationToken);

        if (currentUser == null)
            throw new UnauthorizedAccessException();

        var participant = await context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == command.ConversationId && p.UserId == currentUserId, cancellationToken);

        if (participant == null)
        {
            var isEmployeeOrAdmin = currentUserService.IsEmployee();
            if (!isEmployeeOrAdmin)
                throw new UnauthorizedAccessException();

            participant = new ConversationParticipant
            {
                ConversationId = command.ConversationId,
                UserId = currentUserId,
                LastReadAt = DateTime.UtcNow
            };
            context.ConversationParticipants.Add(participant);
        }
        else
        {
            participant.LastReadAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    //// Assign employee to conversation (support workflow)
    //public async Task AssignEmployeeAsync(AssignEmployeeCommand command, CancellationToken cancellationToken)
    //{
    //    var conversation = await context.Conversations
    //        .Include(c => c.Participants)
    //        .FirstOrDefaultAsync(c => c.Id == command.ConversationId);

    //    if (conversation == null)
    //        throw new Exception("Conversation not found");

    //    var participant = conversation.Participants.FirstOrDefault(p => p.UserId == command.EmployeeId);
    //    if (participant == null)
    //    {
    //        participant = new ConversationParticipant
    //        {
    //            UserId = command.EmployeeId,
    //            ConversationId = command.ConversationId
    //        };
    //        conversation.Participants.Add(participant);
    //    }

    //    await context.SaveChangesAsync(cancellationToken);
    //}

    //public async Task<bool> CanUserAccessConversationAsync(string userId, Guid conversationId)
    //{
    //    var conversation = await context.Conversations
    //        .Include(c => c.Participants)
    //        .FirstOrDefaultAsync(c => c.Id == conversationId);

    //    if (conversation == null)
    //        return false;

    //    // Normal user: must be a participant
    //    if (conversation.Participants.Any(p => p.UserId == userId))
    //        return true;

    //    // Employee/Admin: allow if conversation type = Support
    //    var user = await context.Users
    //        .Include(u => u.EmployeeProfile)
    //        .FirstOrDefaultAsync(u => u.Id == userId);

    //    if (user?.EmployeeProfile != null && conversation.Type == ConversationType.Support)
    //        return true;

    //    return false; 
    //}

    //public async Task SetSignalROnlineAsync(string userId, bool isOnline, CancellationToken cancellationToken)
    //{
    //    var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
    //    if (user == null) return;

    //    user.IsSignalROnline = isOnline;
    //    await context.SaveChangesAsync(cancellationToken);
    //}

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
                    ProfilePhoto = profilePhoto
                },
                LastMessage = lastMessage
            });
        }

        return result.OrderByDescending(c => c.LastMessage?.CreatedAt ?? c.CreatedAt).ToList();
    }

    public async Task<ChatMessageResponse> SendMessageAsync(
        SendMessageCommand command,
        CancellationToken cancellationToken)
    {
        var senderId = currentUserService.Id!;
        var isEmployee = currentUserService.IsEmployee();

        Conversation conversation;

        if (command.ConversationId != null)
        {
            conversation = await LoadConversationAsync(command.ConversationId.Value, cancellationToken);
        }
        else
        {
            if (isEmployee && string.IsNullOrEmpty(command.RecipientId))
                throw new InvalidOperationException("Employee must specify recipient");

            var participants = new List<ConversationParticipant>();

            if (isEmployee)
            {
                participants.AddRange(new[]
                {
                    new ConversationParticipant
                    {
                        UserId = command.RecipientId!,
                        LastReadAt = null
                    },
                    new ConversationParticipant
                    {
                        UserId = senderId,
                        LastReadAt = DateTimeOffset.UtcNow
                    }
                });
            }
            else
            {
                participants.Add(new ConversationParticipant
                {
                    UserId = senderId,
                    LastReadAt = DateTimeOffset.UtcNow
                });
            }

            conversation = new Conversation
            {
                Type = ConversationType.Support,
                CreatedAt = DateTimeOffset.UtcNow,
                Participants = participants
            };

            context.Conversations.Add(conversation);
            await context.SaveChangesAsync(cancellationToken);

            await actionHistoryService.CreateAsync(
                entityId: conversation.Id,
                entityType: EntityType.Conversation,
                eventType: HistoryEventType.Created,
                targetDisplayName: $"Support conversation created",
                cancellationToken: cancellationToken
            );
        }

        var message = new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = senderId,
            Body = command.Body,
            CreatedAt = DateTimeOffset.UtcNow
        };

        context.ChatMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        conversation = await LoadConversationAsync(conversation.Id, cancellationToken);

        await NotifyParticipants(conversation, message, cancellationToken);

        return new ChatMessageResponse
        {
            Id = message.Id,
            SenderId = message.SenderId,
            Body = message.Body,
            CreatedAt = message.CreatedAt,
            ConversationId = conversation.Id,
            IsEmployee = isEmployee
        };
    }

    private async Task<Conversation> LoadConversationAsync(
        Guid conversationId,
        CancellationToken ct)
    {
        return await context.Conversations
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
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new Exception("Conversation not found");
    }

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

    public async Task<List<string>> GetParticipantUserIdsAsync(Guid conversationId)
    {
        return await context.Conversations
            .AsNoTracking()
            .Where(c => c.Id == conversationId)
            .SelectMany(c => c.Participants)
            .Select(p => p.UserId)
            .ToListAsync();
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
