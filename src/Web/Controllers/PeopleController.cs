using ArtsakhApp.Application._Common.Attributes;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Merge;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;
using Azure.Core;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class PeopleController(
    IPersonService personService,
    IFileMetadataService fileMetadataService,
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    [HttpPost("complete-profile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteProfile(
        [FromForm] PersonExtendedCommand request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        await personService.CompletePersonProfileAsync(request, fileMetadataRequests, cancellationToken);
        return Ok();
    }

    [HttpPost("co-owner")]
    public async Task<ActionResult<Guid>> CreateCoOwner(
        [FromBody] CreateCoOwnerCommand request,
        CancellationToken cancellationToken)
    {
        var coOwnerId = await personService.CreateCoOwnerAsync(request, cancellationToken);
        return Ok(coOwnerId);
    }

    [HttpPut]
    [SkipValidation]
    public async Task<IActionResult> UpdatePerson(
        Guid? id,
        [FromForm] PersonDetailsCommand personDetailsRequest,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var personId = id ?? currentUserService.PersonId;

        var validator = new PersonDetailsCommandValidator(context, excludePersonId: personId);
        var validationResult = await validator.ValidateAsync(personDetailsRequest, cancellationToken);

        if (!validationResult.IsValid)
        {
            return BadRequest(ValidationErrorFormatter.Format(validationResult));
        }

        var createFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var personUpdateRequest = new UpdatePersonCommand
        {
            Id = personId,
            PersonDetailsRequest = personDetailsRequest,
            CreateFileMetadataRequests = createFileRequests,
        };

        await personService.UpdatePersonAsync(personUpdateRequest, cancellationToken);

        return NoContent();
    }

    [HttpPut("names")]
    public async Task<IActionResult> UpdateLanguageNames([FromBody] UpdatePersonNameRequest request, CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest("Request body is required.");

        await personService.UpdateLanguageNamesAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpGet("by-social-card")]
    public async Task<ActionResult<PersonSearchMinimalResponse?>> GetBySocialCard(
        [FromQuery] GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var person = await personService.GetBySocialCardAsync(request, cancellationToken);
        return person;
    }

    [HttpGet]
    public async Task<ActionResult<PersonDetailResponse>> GetById(
      [FromQuery] Guid? personId,
      [FromQuery] Language? language,
      CancellationToken cancellationToken)
    {
        var person = await personService.GetPersonDetailByIdAsync(personId, language, cancellationToken);
        return Ok(person);
    }

    [HttpGet("co-owners/by-social-card")]
    public async Task<ActionResult<CoOwnerResponse?>> GetCoOwnerBySocialCard(
        [FromQuery] GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var result = await personService.GetCoOwnerBySocialCardAsync(request, cancellationToken);
        return result;
    }

    [HttpPut("verification-status")]
    public async Task<IActionResult> ChangeVerificationStatus(
        [FromBody] ChangeVerificationStatusCommand request,
        CancellationToken cancellationToken)
    {
        await personService.ChangeVerificationStatusAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("profile")]
    public async Task<ActionResult<PersonDetailResponse>> GetProfile(CancellationToken cancellationToken)
    {
        var result = await personService.GetPersonProfileAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPost("{personId:guid}/translations")]
    public async Task<IActionResult> UpsertPersonTranslations(
        Guid personId,
        [FromBody] List<PersonTranslationDto> translations,
        CancellationToken cancellationToken)
    {
        var command = new UpsertPersonTranslationsCommand
        {
            PersonId = personId,
            Translations = translations
        };

        await personService.UpsertPersonTranslationsAsync(command, cancellationToken);

        return NoContent();
    }

    [HttpGet("{personId:guid}/translations")]
    public async Task<ActionResult<PersonTranslationsResponse>> GetPersonTranslations(
        Guid personId,
        CancellationToken cancellationToken)
    {
        var translations = await personService.GetPersonTranslationsAsync(personId, cancellationToken);
        return Ok(translations);
    }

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

    [HttpGet("non-local-citizens")]
    public async Task<ActionResult<PaginatedList<NonLocalCitizenResponse>>> GetNonLocalCitizens(
       [FromQuery] GetNonLocalCitizensQuery query,
       CancellationToken cancellationToken)
    {
        var result = await personService.GetNonLocalCitizensAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpPost("merge")]
    public async Task<ActionResult<Guid>> MergePeople(
        [FromBody] MergePeopleCommand request,
        CancellationToken cancellationToken)
    {
        var mergedPersonId = await personService.MergePeopleAsync(request, cancellationToken);
        return Ok(mergedPersonId);
    }

    [HttpPut("co-owner")]
    public async Task<IActionResult> UpdateCoOwner(
        [FromBody] UpdateCoOwnerCommand command, 
        CancellationToken cancellationToken)
    {
        await personService.UpdateCoOwnerAsync(command, cancellationToken);
        return NoContent();
    }
}
