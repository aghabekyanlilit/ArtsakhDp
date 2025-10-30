using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Queries;
public interface IPersonQueryService
{
    Task<Result<PersonSearchMinimalResponse?>> GetByIdentityAsync(GetPersonByIdentityQuery request, CancellationToken cancellationToken);
    Task<PersonDetailResponse> GetPersonDetailByIdAsync(Guid? fromPersonId, Guid? personId, Language? lang, CancellationToken cancellationToken);
    Task<PersonTranslationsResponse> GetPersonTranslationsAsync(Guid personId, CancellationToken cancellationToken);
    Task<PaginatedList<PersonResponse>> GetPeopleByFilterAsync(GetPeopleByFilterQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<PersonForNotificationResponse>> GetPeopleForNotificationAsync(GetPeopleForNotificationQuery query, CancellationToken cancellationToken);
    IQueryable<Person> GetUsersForNotification(GetPeopleForNotificationQuery query);
    Task<PersonDetailBaseResponse> GetPersonFormDataByIdAsync(
        GetPersonDetailBaseByIdQuery query,
        CancellationToken cancellationToken);
    Task<MemoryStream?> ExportPeopleByFilterAsync(GetPeopleByFilterQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<OrphanedPersonResponse>> GetOrphanedPeopleAsync(
            GetOrphanedPeopleQuery query,
            CancellationToken cancellationToken);
    Task<Result<PersonSearchMinimalResponse?>> GetBySocialCardAsync(
        GetPersonBySocialCardQuery request,
        CancellationToken cancellationToken);
}
