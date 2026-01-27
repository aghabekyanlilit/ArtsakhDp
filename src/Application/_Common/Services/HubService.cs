using System.Collections.Concurrent;
using ArtsakhApp.Application.Conversations;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.CurrentUsers;
using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application._Common.Services;

public class HubService : Hub
{
    private readonly IConversationService _conversationService;
    private readonly ICurrentUserService _currentUserService;
    private static readonly ConcurrentDictionary<string, HashSet<string>> ConnectionGroups
    = new();
    private static readonly ConcurrentDictionary<string, HashSet<string>> UserConnections = new();

    public HubService(IConversationService conversationService, 
        ICurrentUserService currentUserService)
    {
        _conversationService = conversationService;
        _currentUserService = currentUserService;
    }

    public async Task SendMessage(Guid conversationId, string body)
    {
        var senderId = Context.UserIdentifier;
        var cancellationToken = Context.ConnectionAborted;

        if (string.IsNullOrEmpty(senderId))
        {
            throw new HubException("User is not authenticated.");
        }

        var addMessageCommand = new AddMessageCommand
        {
            ConversationId = conversationId,
            SenderId = senderId,
            Body = body
        };

        var messageResponse = await _conversationService.AddMessageAsync(addMessageCommand, cancellationToken);

        await Clients.Group(conversationId.ToString())
            .SendAsync("ReceiveMessage", messageResponse);
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        var cancellationToken = Context.ConnectionAborted;

        if (string.IsNullOrEmpty(userId))
        {
            throw new HubException("User is not authenticated.");
        }

        var connections = UserConnections.GetOrAdd(userId, _ => new HashSet<string>());
        lock (connections)
        {
            connections.Add(Context.ConnectionId);
        }

        if (connections.Count == 1)
        {
            await _conversationService.SetSignalROnlineAsync(userId, true, cancellationToken);
        }

        var query = new GetUserConversationsQuery
        {
           PageNumber = 1,
           PageSize = 10
        };  

        var conversations = await _conversationService.GetUserConversationsAsync(query, cancellationToken);

        foreach (var conv in conversations.Items)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, conv.Id.ToString());

            var groups = ConnectionGroups.GetOrAdd(Context.ConnectionId, _ => new HashSet<string>());
            lock (groups) groups.Add(conv.Id.ToString());
        }

        if (!_currentUserService.IsEmployee() || _currentUserService.IsEmployee())
        {
            const string supportGroup = "SupportInbox";
            await Groups.AddToGroupAsync(Context.ConnectionId, supportGroup);

            var groups = ConnectionGroups.GetOrAdd(Context.ConnectionId, _ => new HashSet<string>());
            lock (groups)
            {
                groups.Add(supportGroup);
            }
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinConversation(Guid conversationId)
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId))
            throw new HubException("User not authenticated");

        var canJoin = await _conversationService.CanUserAccessConversationAsync(userId, conversationId);
        if (!canJoin)
            throw new HubException("Forbidden");

        // 1️⃣ Add current connection to the group safely
        var currentGroups = ConnectionGroups.GetOrAdd(Context.ConnectionId, _ => new HashSet<string>());
        lock (currentGroups)
        {
            currentGroups.Add(conversationId.ToString());
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, conversationId.ToString());

        // 2️⃣ Add all other online participants to the group
        var participantIds = await _conversationService.GetParticipantUserIdsAsync(conversationId);
        foreach (var participantId in participantIds.Where(p => p != userId))
        {
            if (UserConnections.TryGetValue(participantId, out var connectionCount))
            {
                // Get connections safely
                var connectionIds = ConnectionGroups
                    .Where(kvp => kvp.Key == participantId) // or track connections by userId if you have mapping
                    .SelectMany(kvp => kvp.Value)
                    .ToList();

                foreach (var connectionId in connectionIds)
                {
                    var otherGroups = ConnectionGroups.GetOrAdd(connectionId, _ => new HashSet<string>());
                    lock (otherGroups)
                    {
                        otherGroups.Add(conversationId.ToString());
                    }
                    await Groups.AddToGroupAsync(connectionId, conversationId.ToString());
                }
            }
        }
    }


    public async Task LeaveConversation(Guid conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, conversationId.ToString());

        if (ConnectionGroups.TryGetValue(Context.ConnectionId, out var groups))
            lock (groups) groups.Remove(conversationId.ToString());
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        var cancellationToken = Context.ConnectionAborted;

        if (!string.IsNullOrEmpty(userId))
        {
            if (UserConnections.TryGetValue(userId, out var userConnections))
            {
                lock (userConnections)
                {
                    userConnections.Remove(Context.ConnectionId);
                    if (userConnections.Count == 0)
                    {
                        UserConnections.TryRemove(userId, out _);
                        //await _conversationService.SetSignalROnlineAsync(userId, false, cancellationToken);
                    }
                }
            }
        }

        if (ConnectionGroups.TryRemove(Context.ConnectionId, out var groups))
        {
            foreach (var groupId in groups)
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupId);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }
}
