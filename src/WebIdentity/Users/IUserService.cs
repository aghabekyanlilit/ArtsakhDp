using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands;

namespace ArtsakhApp.WebIdentity.Users;

public interface IUserService
{
    Task CompleteUserProfileAsync(PersonExtendedCommand request, List<CreateFileMetadataCommand> createFileRequests, CancellationToken cancellationToken);
}
