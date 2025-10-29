using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

[Authorize]
public class PeopleQueryController(
    IPersonService personService) : ApiControllerBase
{
    [HttpGet("by-filter")]
    public async Task<ActionResult<PaginatedList<PersonResponse>>> GetPeopleByFilter(
    [FromQuery] GetPeopleByFilterQuery query,
    CancellationToken cancellationToken)
    {
        var result = await personService.GetPeopleByFilterAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("for-notifications")]
    public async Task<ActionResult<PaginatedList<PersonForNotificationResponse>>> GetPeopleForNotification(
        [FromQuery] GetPeopleForNotificationQuery query,
        CancellationToken cancellationToken)
    {
        var result = await personService.GetPeopleForNotificationAsync(query, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = Policies.EmployeeOnly)]
    [HttpGet("non-local-citizens")]
    public async Task<ActionResult<PaginatedList<NonLocalCitizenResponse>>> GetNonLocalCitizens(
       [FromQuery] GetNonLocalCitizensQuery query,
       CancellationToken cancellationToken)
    {
        var result = await personService.GetNonLocalCitizensAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("by-social-card")]
    public async Task<Result<PersonSearchMinimalResponse?>> GetBySocialCard(
       [FromQuery] GetPersonByIdentityQuery request, CancellationToken cancellationToken)
    {
        var person = await personService.GetBySocialCardAsync(request, cancellationToken);
        return person;
    }

    [HttpGet]
    public async Task<ActionResult<PersonDetailResponse>> GetById(
         [FromQuery] Guid? fromPersonId,
         [FromQuery] Guid? personId,
         [FromQuery] Language? language,
         CancellationToken cancellationToken)
    {
        var person = await personService.GetPersonDetailByIdAsync(fromPersonId, personId, language, cancellationToken);
        return Ok(person);
    }


    [HttpGet("export")]
    public async Task<ActionResult> ExportPeopleByFilter([FromQuery] GetPeopleByFilterQuery query, CancellationToken cancellationToken)
    {
        var stream = await personService.ExportPeopleByFilterAsync(query, cancellationToken);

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
        var result = await personService.GetOrphanedPeopleAsync(query, cancellationToken);
        return Ok(result);
    }
}
