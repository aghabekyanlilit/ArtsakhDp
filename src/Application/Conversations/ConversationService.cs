using System.Text.RegularExpressions;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Azure.Core;
using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application.Conversations;

public class ConversationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IHubContext<HubService> hubContext) : IConversationService
{
    public async Task<Guid> GetOrCreateConversationAsync(
        GetOrCreateConversationCommand command,
        CancellationToken cancellationToken)
    {
        Conversation? conversation = null;

        // 🔹 DIRECT CHAT (user ↔ user, admin ↔ user, employee ↔ user)
        //if (command.Type == ConversationType.Direct)
        //{
        //    if (string.IsNullOrEmpty(command.TargetUserId))
        //        throw new ArgumentException("TargetUserId is required for direct conversation.");

        //    conversation = await context.Conversations
        //        .Include(c => c.Participants)
        //        .Where(c => c.Type == ConversationType.Direct)
        //        .FirstOrDefaultAsync(c =>
        //            c.Participants.Count == 2 &&
        //            c.Participants.Any(p => p.UserId == command.InitiatorId) &&
        //            c.Participants.Any(p => p.UserId == command.TargetUserId),
        //            cancellationToken);
        //}

        //else if (command.Type == ConversationType.Support)
        //{
            conversation = await context.Conversations
                .Include(c => c.Participants)
                .Where(c => c.Type == ConversationType.Support)
                .FirstOrDefaultAsync(c =>
                    c.Participants.Any(p => p.UserId == command.InitiatorId),
                    cancellationToken);
        //}

        if (conversation != null)
            return conversation.Id;

        conversation = new Conversation
        {
            Type = ConversationType.Support,
            CreatedAt = DateTime.UtcNow,
            Participants = new List<ConversationParticipant>
            {
                new()
                {
                    UserId = command.InitiatorId
                }
            }
        };

        //if (command.Type == ConversationType.Direct && command.TargetUserId != null)
        //{
        //    conversation.Participants.Add(new ConversationParticipant
        //    {
        //        UserId = command.TargetUserId
        //    });
        //}

        context.Conversations.Add(conversation);
        await context.SaveChangesAsync(cancellationToken);

        return conversation.Id;
    }

    public async Task<ChatMessageResponse> AddMessageAsync(AddMessageCommand command, CancellationToken cancellationToken)
    {
        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId) 
            ?? throw new NotFoundException(nameof(Conversation));

        if (!conversation.Participants.Any(p => p.UserId == command.SenderId))
            throw new UnauthorizedAccessException("User not part of conversation");

        var message = new ChatMessage
        {
            ConversationId = command.ConversationId,
            SenderId = command.SenderId,
            Body = command.Body,
        };

        context.ChatMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        return new ChatMessageResponse
        {
            Id = message.Id,
            SenderId = message.SenderId,
            Body = message.Body,
            CreatedAt = message.CreatedAt
        };
    }

    public async Task<PaginatedList<ConversationResponse>> GetUserConversationsAsync(
        GetUserConversationsQuery request,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(request.Language);
        var currentUserId = currentUserService.Id;

        var conversationIdsQuery = context.Conversations
            .AsNoTracking()
            .Where(c => c.Type == ConversationType.Support)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => c.Id);

        var totalCount = await conversationIdsQuery.CountAsync(cancellationToken);

        var pagedConversationIds = await conversationIdsQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        if (!pagedConversationIds.Any())
            return new PaginatedList<ConversationResponse>(new List<ConversationResponse>(), totalCount, request.PageNumber, request.PageSize);

        var conversations = await context.Conversations
            .AsNoTracking()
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
                        SenderEmployeeFirstName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.FirstName : null,
                        SenderEmployeeLastName = m.Sender.EmployeeProfile != null ? m.Sender.EmployeeProfile.LastName : null,
                        SenderPersonTranslations = m.Sender.Person.PersonTranslations,
                        m.Body,
                        m.CreatedAt
                    })
                    .FirstOrDefault(),
                Participant = c.Participants
                    .Where(p => p.UserId != currentUserId && p.User.EmployeeProfile == null)
                    .Select(p => new
                    {
                        p.UserId,
                        Translations = p.User.Person.PersonTranslations,
                        p.LastReadAt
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

                string? senderName = null;
                if (c.LastMessage != null)
                {
                    senderName = c.LastMessage?.SenderEmployeeFirstName != null
                        ? c.LastMessage.SenderEmployeeFirstName + " " + c.LastMessage.SenderEmployeeLastName
                        : c.LastMessage?.SenderPersonTranslations
                            .Where(t => t.Language == langCode)
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                          ?? c.LastMessage?.SenderPersonTranslations
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault();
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
                        LastReadAt = c.Participant.LastReadAt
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
                        : c.Conversation.Messages.Count(m => m.CreatedAt > c.UserLastReadAt)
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

        var query = context.ChatMessages
            .Where(m => m.ConversationId == request.ConversationId)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new ChatMessageResponse
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName =
                    m.Sender.EmployeeProfile != null
                        ? m.Sender.EmployeeProfile.FirstName + " " + m.Sender.EmployeeProfile.LastName
                        : m.Sender.Person.PersonTranslations
                            .Where(t => t.Language == langCode)
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault()
                            ?? m.Sender.Person.PersonTranslations
                            .Select(t => t.FirstName + " " + t.LastName)
                            .FirstOrDefault(),
                Body = m.Body,
                CreatedAt = m.CreatedAt
            });

        return await query.PaginatedListAsync(
            request.PageNumber,
            request.PageSize,
            cancellationToken);
    }

    public async Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken)
    {
        var participant = await context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == command.ConversationId && p.UserId == command.UserId);

        if (participant == null)
            throw new UnauthorizedAccessException();

        participant.LastReadAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    // Assign employee to conversation (support workflow)
    public async Task AssignEmployeeAsync(AssignEmployeeCommand command, CancellationToken cancellationToken)
    {
        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId);

        if (conversation == null)
            throw new Exception("Conversation not found");

        var participant = conversation.Participants.FirstOrDefault(p => p.UserId == command.EmployeeId);
        if (participant == null)
        {
            participant = new ConversationParticipant
            {
                UserId = command.EmployeeId,
                ConversationId = command.ConversationId
            };
            conversation.Participants.Add(participant);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> CanUserAccessConversationAsync(string userId, Guid conversationId)
    {
        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        if (conversation == null)
            return false;

        // Normal user: must be a participant
        if (conversation.Participants.Any(p => p.UserId == userId))
            return true;

        // Employee/Admin: allow if conversation type = Support
        var user = await context.Users
            .Include(u => u.EmployeeProfile)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user?.EmployeeProfile != null && conversation.Type == ConversationType.Support)
            return true;

        return false; 
    }

    public async Task SetSignalROnlineAsync(string userId, bool isOnline, CancellationToken cancellationToken)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return;

        user.IsSignalROnline = isOnline;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ConversationResponse?> GetConversationAsync(string userId, CancellationToken cancellationToken)
    {
        var conversation = await context.Conversations
            .AsNoTracking()
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                    .ThenInclude(u => u.Person)
                        .ThenInclude(p => p.PersonTranslations)
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c =>
                c.Participants.Any(p => p.UserId == userId
                && c.Type == ConversationType.Support),
                cancellationToken);

        if (conversation == null)
            return null;

        var participant = conversation.Participants
            .First(p => p.UserId != currentUserService.Id);

        return new ConversationResponse
        {
            Id = conversation.Id,
            Type = conversation.Type,
            CreatedAt = conversation.CreatedAt,
            Participant = new ParticipantResponse
            {
                UserId = participant.UserId,
                DisplayName = "Participant",
                LastReadAt = participant.LastReadAt
            },
            LastMessage = conversation.Messages
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => new ChatMessageResponse
                {
                    Id = m.Id,
                    SenderId = m.SenderId,
                    SenderName = "Sender",
                    Body = m.Body,
                    CreatedAt = m.CreatedAt
                })
                .FirstOrDefault()
        };
    }

    public async Task<ChatMessageResponse> SendMessageAsync(SendMessageCommand command, CancellationToken cancellationToken)
    {
        Conversation conversation = await context.Conversations
                .Include(c => c.Participants)
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == command.ConversationId, cancellationToken)
                ?? throw new NotFoundException("Conversation not found");

        var message = new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = currentUserService.Id!,
            Body = command.Body,
            CreatedAt = DateTimeOffset.UtcNow
        };

        context.ChatMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        var response = new ChatMessageResponse
        {
            Id = message.Id,
            SenderId = message.SenderId,
            Body = message.Body,
            CreatedAt = message.CreatedAt
        };

        await hubContext.Clients.Group(conversation.Id.ToString())
            .SendAsync("ReceiveMessage", response);

        //await hubContext.Clients.User(targetUserId)
        //    .SendAsync("ReceiveMessage", messageResponse);

        return response;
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
