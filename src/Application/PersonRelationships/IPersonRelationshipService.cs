using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships;
public interface IPersonRelationshipService
{
    Task<Result> AttachFamilyMemberAsync(AttachFamilyMemberRequest request, CancellationToken cancellationToken);
    Task<Result> AddFamilyMemberAsync(AddFamilyMemberCommand request, List<CreateFileMetadataCommand> createFileRequests, CancellationToken cancellationToken);
    Task<Result> UpdateFamilyMemberAsync(
        UpdateFamilyMemberCommand request,
        List<Guid> deletedFileRequets,
        List<CreateFileMetadataCommand> createFileRequests,
        CancellationToken cancellationToken);
    Task<List<FamilyMemberResponse>> GetFamilyMembersAsync(CancellationToken cancellationToken);

    Task<FamilyMemberDetailResponse> GetFamilyMemberDetailByIdAsync(
        Guid toPersonId,
        Language? lang,
        CancellationToken cancellationToken);

    Task<Result> UpdateRelationshipTypeAsync(UpdateRelationshipTypeCommand request, CancellationToken cancellationToken);
    Task<PaginatedList<FamilyHeadResponse>> GetFamilyHeadsAsync(
        GetFamilyHeadsByFilterQuery query,
        CancellationToken cancellationToken);

    Task<FamilyPageResponse> GetFamilyPageAsync(
        Guid? id, 
        CancellationToken cancellationToken);
}
