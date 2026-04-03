using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Application.People.Queries;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class PeopleQueriesController(
    IPersonQueryService personQueryService) : ApiControllerBase
{
    [HttpGet("by-filter")]
    public async Task<ActionResult<PaginatedList<PersonResponse>>> GetPeopleByFilter(
        [FromQuery] GetPeopleByFilterQuery query,
        CancellationToken cancellationToken)
    {
        var result = await personQueryService.GetPeopleByFilterAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("form-data")]
    public async Task<ActionResult<PersonDetailBaseResponse>> GetPersonFormDataById(
        [FromQuery] GetPersonDetailBaseByIdQuery query,
        CancellationToken cancellationToken)
    {
        var result = await personQueryService.GetPersonFormDataByIdAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("form-data/step2")]
    public async Task<ActionResult<PersonStep2DataResponse>> GetPersonStep2DataById(
        [FromQuery] GetPersonDetailBaseByIdQuery query,
        CancellationToken cancellationToken)
    {
        var result = await personQueryService.GetPersonStep2DataByIdAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("for-notifications")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    public async Task<ActionResult<PaginatedList<PersonForNotificationResponse>>> GetPeopleForNotification(
        [FromQuery] GetPeopleForNotificationQuery query,
        CancellationToken cancellationToken)
    {
        var result = await personQueryService.GetPeopleForNotificationAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("by-identity")]
    public async Task<Result<PersonSearchMinimalResponse?>> GetByIdentity(
       [FromQuery] GetPersonByIdentityQuery request, CancellationToken cancellationToken)
    {
        var person = await personQueryService.GetByIdentityAsync(request, cancellationToken);
        return person;
    }

    [HttpGet]
    public async Task<ActionResult<PersonDetailResponse>> GetById(
         [FromQuery] Guid? fromPersonId,
         [FromQuery] Guid? personId,
         [FromQuery] Language? language,
         CancellationToken cancellationToken)
    {
        var person = await personQueryService.GetPersonDetailByIdAsync(fromPersonId, personId, language, cancellationToken);
        return Ok(person);
    }

    [HttpGet("export")]
    public async Task<ActionResult> ExportPeopleByFilter([FromQuery] GetPeopleByFilterQuery query, CancellationToken cancellationToken)
    {
        var stream = await personQueryService.ExportPeopleByFilterAsync(query, cancellationToken);

        if (stream == null)
        {
            return NoContent();
        }
        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var fileName = string.Concat(DateTime.Now.ToString(), ".xlsx");
        return File(stream, contentType, fileName);
    }

    [HttpGet("orphaned")]
    public async Task<ActionResult<PaginatedList<OrphanedPersonResponse>>> GetOrphanedPeople(
        [FromQuery] GetOrphanedPeopleQuery query, 
        CancellationToken cancellationToken)
    {
        var result = await personQueryService.GetOrphanedPeopleAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{personId:guid}/translations")]
    public async Task<ActionResult<PersonTranslationsResponse>> GetPersonTranslations(
       Guid personId,
       CancellationToken cancellationToken)
    {
        var translations = await personQueryService.GetPersonTranslationsAsync(personId, cancellationToken);
        return Ok(translations);
    }

    [HttpGet("by-social-card")]
    public async Task<ActionResult<PersonSearchMinimalResponse?>> GetBySocialCard(
        [FromQuery] GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var person = await personQueryService.GetBySocialCardAsync(request, cancellationToken);
        return Ok(person);
    }

    [HttpGet("name-photo")]
    public async Task<ActionResult<PersonNamePhotoResponse>> GetPersonNameAndPhoto(
       [FromQuery] GetPersonNameAndPhotoQuery query,
       CancellationToken cancellationToken)
    {
        var response = await personQueryService.GetPersonNameAndPhotoAsync(query, cancellationToken);
        return Ok(response);
    }

    [HttpGet("check-social-card/{socialCard}")]
    public async Task<ActionResult<CheckSocialCardResponse>> CheckSocialCard(string socialCard, [FromQuery] Guid? personId, CancellationToken cancellationToken)
    {
        var response = await personQueryService.GetPersonIdBySocialCardAsync(socialCard, personId, cancellationToken);
        return Ok(response);
    }
}
