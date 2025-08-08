using ArtsakhApp.WebIdentity.Users.Models.Commands;

namespace ArtsakhApp.WebIdentity.Users;

public interface IUserService
{
    Task ChangePhoneNumberAsync(ChangePhoneNumberCommand request, CancellationToken cancellationToken);
    Task ChangeEmailAsync(ChangeEmailCommand request, CancellationToken cancellationToken);
    Task DisableUserAsync(DisableUserCommand request, CancellationToken cancellationToken);
    Task RestoreUserAsync(string userId, CancellationToken cancellationToken);
}
