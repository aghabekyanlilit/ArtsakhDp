using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CoOwners.Models.Commands.Update;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Merge;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public interface IPersonService
{
    //creation
    Task<Guid> StartPersonProfileAsync(PersonBasicCommand request, CancellationToken cancellationToken); // phase 1
    Task<Guid> CreateFamilyMemberAsync(UpsertFamilyMemberCommand request, List<CreateFileMetadataCommand> createFileMetadataRequests, CancellationToken cancellationToken);

    //update
    void UpdateBasicInfo(Person person, PersonBasicCommand request, CancellationToken cancellationToken);
    Task UpdatePersonAsync(UpdatePersonCommand request, CancellationToken cancellationToken);
    Task UpdateLanguageNamesAsync(UpdatePersonNameCommand request, CancellationToken cancellationToken);
    Task ChangeVerificationStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
    Task UpsertPersonTranslationsAsync(UpsertPersonTranslationsCommand request, CancellationToken cancellationToken);

    Task<Result<PersonSearchMinimalResponse?>> GetBySocialCardAsync(GetPersonByIdentityQuery request, CancellationToken cancellationToken);
    Task<PersonDetailResponse> GetPersonDetailByIdAsync(Guid? personId, Language? lang, CancellationToken cancellationToken);
    Task<PersonDetailResponse> GetPersonProfileAsync(CancellationToken cancellationToken);
    Task<PersonTranslationsResponse> GetPersonTranslationsAsync(Guid personId, CancellationToken cancellationToken);
    Task<PaginatedList<PersonResponse>> GetPeopleByFilterAsync(GetPeopleByFilterQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<PersonForNotificationResponse>> GetPeopleForNotificationAsync(GetPeopleForNotificationQuery query, CancellationToken cancellationToken);
    IQueryable<Person> GetUsersForNotification(GetPeopleForNotificationQuery query);
    Task<PersonDetailBaseResponse> GetPersonDetailBaseByIdAsync(
        Guid personId,
        Language lang,
        CancellationToken cancellationToken);

    Task<PaginatedList<NonLocalCitizenResponse>> GetNonLocalCitizensAsync(
         GetNonLocalCitizensQuery query,
         CancellationToken cancellationToken);
    Task<Guid> MergePeopleAsync(MergePeopleCommand request, CancellationToken cancellationToken);
}
