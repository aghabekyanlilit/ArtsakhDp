using Microsoft.AspNetCore.SignalR;
using OpenIddict.Abstractions;

namespace ArtsakhApp.Application._Common.Providers;

public class HubUserIdProvider : IUserIdProvider
{
    public virtual string? GetUserId(HubConnectionContext connection)
    {
        return connection.User?
            .FindFirst(OpenIddictConstants.Claims.Subject)?
            .Value;
    }
}
