using ArtsakhApp.WebIdentity.Identity.Auth.Models.Commands;

namespace ArtsakhApp.WebIdentity.Identity.Auth;

public interface IAuthService
{
    Task ChangePasswordAsync(ChangePasswordCommand request, CancellationToken cancellationToken);
    Task ChangeForgottenPasswordAsync(ChangeForgottenPasswordCommand request, CancellationToken cancellationToken);
    Task ResetPasswordAsync(ResetPasswordCommand request, CancellationToken cancellationToken);
}
