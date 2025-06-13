using ArtsakhApp.WebIdentity.Users.Models;

namespace ArtsakhApp.WebIdentity.Identity.Auth;

public interface IAuthService
{
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken);
    Task ChangeForgottenPasswordAsync(ChangeForgottenPasswordRequest request, CancellationToken cancellationToken);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}
