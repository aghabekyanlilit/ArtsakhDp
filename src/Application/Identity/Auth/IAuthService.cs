using ArtsakhApp.Application.Identity.Auth.Models.Commands;

namespace ArtsakhApp.Application.Identity.Auth;

public interface IAuthService
{
    Task ValidateCurrentPasswordAsync(ValidatePasswordCommand request, CancellationToken cancellationToken);
    Task ChangePasswordAsync(ChangePasswordCommand request, CancellationToken cancellationToken);
    Task ChangeForgottenPasswordAsync(ChangeForgottenPasswordCommand request, CancellationToken cancellationToken);
    Task ResetPasswordAsync(ResetPasswordCommand request, CancellationToken cancellationToken);
}
