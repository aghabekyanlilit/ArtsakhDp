using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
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
    Task<Guid> StartPersonProfileAsync(PersonBasicCommand request, CancellationToken cancellationToken); // phase 1
    Task CompletePersonProfileAsync(PersonExtendedCommand request, List<CreateFileMetadataCommand> createFileMetadataRequests, CancellationToken cancellationToken); // phase 2
    Task<Guid> CreatePersonAsync(PersonDetailsCommand request, List<CreateFileMetadataCommand> createFileMetadataRequests, CancellationToken cancellationToken); // full family member creation
    Task<Guid> CreateCoOwnerAsync(CreateCoOwnerCommand request, CancellationToken cancellationToken);

    Task UpdateBasicInfoAsync(Guid? personId, Person? person, PersonBasicCommand request, CancellationToken cancellationToken);
    Task UpdatePersonAsync(UpdatePersonCommand request, CancellationToken cancellationToken);
    Task UpdateLanguageNamesAsync(UpdatePersonNameRequest request, CancellationToken cancellationToken);
    Task ChangeVerificationStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
    Task UpsertPersonTranslationsAsync(UpsertPersonTranslationsCommand request, CancellationToken cancellationToken);
    Task UpdateCoOwnerAsync(UpdateCoOwnerCommand request, CancellationToken cancellationToken);

    Task<PersonSearchMinimalResponse?> GetBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken);
    Task<PersonDetailResponse> GetPersonDetailByIdAsync(Guid? personId, Language? lang, CancellationToken cancellationToken);
    Task<CoOwnerResponse?> GetCoOwnerBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken);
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
