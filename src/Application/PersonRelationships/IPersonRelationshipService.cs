using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain.Enums;


namespace ArtsakhApp.Application.PersonRelationships;
public interface IPersonRelationshipService
{
    Task<Result> AttachFamilyMemberAsync(
        AttachFamilyMemberRequest request, 
        CancellationToken cancellationToken);
    Task<Result> AddFamilyMemberAsync(
        AddFamilyMemberCommand request, 
        List<CreateFileMetadataCommand> createFileRequests, 
        CancellationToken cancellationToken);
    Task<Result> UpdateFamilyMemberAsync(
        UpdateFamilyMemberCommand request,
        List<CreateFileMetadataCommand> createFileRequests,
        CancellationToken cancellationToken);
    Task<Result> UpdateRelationshipTypeAsync(
        UpdateRelationshipTypeCommand request, 
        CancellationToken cancellationToken);
    Task DeletePersonRelationshipAsync(
        Guid personRelationshipId, 
        CancellationToken cancellationToken);

    //queries

    Task<FamilyMemberDetailResponse> GetFamilyMemberDetailByIdAsync(
        GetFamilyMemberDetailByIdQuery request,
        CancellationToken cancellationToken);
    Task<PaginatedList<FamilyHeadResponse>> GetFamilyHeadsAsync(
        GetFamilyHeadsByFilterQuery query,
        CancellationToken cancellationToken);
    Task<FamilyPageResponse> GetFamilyPageAsync(
        Guid? id, 
        Language? language,
        CancellationToken cancellationToken);

    Task<MemoryStream?> ExportFamilyHeadsAsync(GetFamilyHeadsByFilterQuery query, CancellationToken cancellationToken);
    Task<List<FamilyParticipationResponse>> GetPersonFamilyParticipationsAsync(Guid? id, CancellationToken cancellationToken);
}
