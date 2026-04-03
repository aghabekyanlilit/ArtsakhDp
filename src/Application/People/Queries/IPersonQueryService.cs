using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Queries;
public interface IPersonQueryService
{
    //identity
    Task<PersonSearchMinimalResponse?> GetBySocialCardAsync(
      GetPersonBySocialCardQuery request,
      CancellationToken cancellationToken);
    Task<Result<PersonSearchMinimalResponse?>> GetByIdentityAsync(
        GetPersonByIdentityQuery request, 
        CancellationToken cancellationToken);
    Task<CheckSocialCardResponse> GetPersonIdBySocialCardAsync(
        string socialCard, 
        Guid? personId,
        CancellationToken cancellationToken);

    //details
    Task<PersonDetailResponse> GetPersonDetailByIdAsync(
        Guid? fromPersonId, 
        Guid? personId, 
        Language? lang, 
        CancellationToken cancellationToken);
    Task<PersonDetailBaseResponse> GetPersonFormDataByIdAsync(
       GetPersonDetailBaseByIdQuery query,
       CancellationToken cancellationToken);
    Task<PersonStep2DataResponse> GetPersonStep2DataByIdAsync(
       GetPersonDetailBaseByIdQuery query,
       CancellationToken cancellationToken);
    Task<PersonTranslationsResponse> GetPersonTranslationsAsync(
        Guid personId,
        CancellationToken cancellationToken);

    //filter
    Task<PaginatedList<PersonResponse>> GetPeopleByFilterAsync(
        GetPeopleByFilterQuery query, 
        CancellationToken cancellationToken);

    //notification
    Task<PaginatedList<PersonForNotificationResponse>> GetPeopleForNotificationAsync(
        GetPeopleForNotificationQuery query, 
        CancellationToken cancellationToken);
    IQueryable<Person> GetUsersForNotification(GetPeopleForNotificationQuery query);

    //export
    Task<MemoryStream?> ExportPeopleByFilterAsync(GetPeopleByFilterQuery query, CancellationToken cancellationToken);

    //orphaned
    Task<PaginatedList<OrphanedPersonResponse>> GetOrphanedPeopleAsync(
            GetOrphanedPeopleQuery query,
            CancellationToken cancellationToken);

    Task<PersonNamePhotoResponse> GetPersonNameAndPhotoAsync(
        GetPersonNameAndPhotoQuery query,
        CancellationToken cancellationToken);
}
