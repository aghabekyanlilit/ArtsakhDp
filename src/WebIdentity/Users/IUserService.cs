using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.WebIdentity.Users.Models.Commands;

namespace ArtsakhApp.WebIdentity.Users;

public interface IUserService
{
    Task CompleteUserProfileAsync(PersonExtendedCommand request, List<CreateFileMetadataCommand> createFileRequests, CancellationToken cancellationToken);
    Task ChangePhoneNumberAsync(ChangePhoneNumberCommand request, CancellationToken cancellationToken);
    Task ChangeEmailAsync(ChangeEmailCommand request, CancellationToken cancellationToken);
    Task DisableUserAsync(string userId, CancellationToken cancellationToken);
    Task RestoreUserAsync(string userId, CancellationToken cancellationToken);
}
