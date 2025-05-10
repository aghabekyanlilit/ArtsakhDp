using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Application.PersonRelationships.Models;

namespace ArtsakhApp.Application.PersonRelationships;
public interface IPersonRelationshipService
{
    Task<Result> AttachFamilyMemberAsync(AttachFamilyMemberRequest request, CancellationToken cancellationToken);
    Task<Result> AddFamilyMemberAsync(AddFamilyMemberRequest request, List<CreateFileMetadataRequest> createFileBaseRequests, CancellationToken cancellationToken);
}
