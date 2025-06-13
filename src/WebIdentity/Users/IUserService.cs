using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.People.Models;

namespace ArtsakhApp.WebIdentity.Users;

public interface IUserService
{
    Task CompleteUserProfileAsync(PersonExtendedRequest request, List<CreateFileMetadataRequest> createFileRequests, CancellationToken cancellationToken);
}
