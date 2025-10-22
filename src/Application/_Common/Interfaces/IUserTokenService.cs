namespace ArtsakhApp.Application._Common.Interfaces;
public interface IUserTokenService
{
    Task RevokeUserTokensAsync(string userId, CancellationToken cancellationToken = default);
}
