using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Application.PersonRelationships.Models;

namespace ArtsakhApp.Application.PersonRelationships;
public interface IPersonRelationshipService
{
    Task<Result> AttachFamilyMemberAsync(AttachFamilyMemberRequest request, CancellationToken cancellationToken);
    Task<Result> AddFamilyMemberAsync(AddFamilyMemberRequest request, List<CreateFileMetadataRequest> createFileRequests, CancellationToken cancellationToken);
    Task<Result> UpdateFamilyMemberAsync(
        UpdateFamilyMemberRequest request,
        List<Guid> deletedFileRequets,
        List<CreateFileMetadataRequest> createFileRequests,
        CancellationToken cancellationToken);
    Task<List<MiniPersonInfoResponse>> GetFamilyMembersAsync(CancellationToken cancellationToken);
}
