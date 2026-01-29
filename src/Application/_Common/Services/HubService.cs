using Microsoft.AspNetCore.SignalR;

namespace ArtsakhApp.Application._Common.Services;

public class HubService : Hub
{
    /// <summary>
    /// Called when a user connects to SignalR
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId))
            throw new HubException("User is not authenticated.");

        // Optional: update online status in DB if you want persistent online badges
        // await _conversationService.SetSignalROnlineAsync(userId, true, Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called when a user disconnects from SignalR
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            // Optional: update online status
            // await _conversationService.SetSignalROnlineAsync(userId, false, Context.ConnectionAborted);
        }

        await base.OnDisconnectedAsync(exception);
    }
}



