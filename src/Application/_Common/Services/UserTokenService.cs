using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.WebIdentity._Common.Helpers;
using OpenIddict.Abstractions;

namespace ArtsakhApp.Application._Common.Services;
public class UserTokenService(IOpenIddictTokenManager tokenManager) : IUserTokenService
{
    public async Task RevokeUserTokensAsync(string userId, CancellationToken cancellationToken = default)
    {
        var tokens = await tokenManager.FindBySubjectAsync(userId, cancellationToken).ToListAsync();

        foreach (var token in tokens)
        {
            await tokenManager.TryRevokeAsync(token, cancellationToken);
        }
    }
}
