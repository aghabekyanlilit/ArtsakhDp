using ArtsakhApp.Application._Common.Attributes;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models.Commands.Merge;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Application.PersonFiles;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Domain.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

[Authorize]
public class PeopleController(
    IPersonService personService,
    IFileMetadataService fileMetadataService,
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IPersonFileService personFileService) : ApiControllerBase
{
    [HttpPost("complete-profile")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteProfile(
        [FromForm] PersonExtendedCommand request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var personId = currentUserService.PersonId;

        if (personId == null)
        {
            return BadRequest("Current user does not have an associated person profile.");
        }

        if (files == null || files.Count == 0)
            throw new RestApiResponseException("At least one file must be attached.");

        var personDetailsRequest = new PersonDetailsCommand
        {
            Identity = request.Identity,
            Address = request.Address,
            Common = request.Common,
            Specific = request.Specific,
        };

        return await HandlePersonUpdateAsync(personId.Value, personDetailsRequest, files, cancellationToken);
    }

    [HttpPut]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [SkipValidation]
    public async Task<IActionResult> UpdatePerson(
        Guid? id,
        [FromForm] PersonDetailsCommand personDetailsRequest,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var personId = id ?? currentUserService.PersonId;

        if (personId == null)
        {
            return BadRequest("Current user does not have an associated person profile.");
        }

        var existingFiles = await personFileService.GetPersonFilesAsync(
            (Guid)personId,
            cancellationToken);

        var hasExistingFiles = existingFiles?.Any() == true;
        var hasNewFiles = files != null && files.Any();

        if (!hasExistingFiles && !hasNewFiles)
            throw new RestApiResponseException("At least one file must be attached.");

        IValidator<PersonDetailsCommand> validator = new PersonDetailsCommandValidator(context, excludePersonId: personId);

        var validationResult = await validator.ValidateAsync(personDetailsRequest, cancellationToken);

        if (!validationResult.IsValid)
        {
            return BadRequest(ValidationErrorFormatter.Format(validationResult));
        }

        return await HandlePersonUpdateAsync(personId.Value, personDetailsRequest, files ?? [], cancellationToken);
    }

    [HttpPut("family-member-details")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [SkipValidation]
    public async Task<IActionResult> UpdateFamilyMemberDetails(
       Guid id,
       [FromForm] UpsertFamilyMemberCommand request,
       List<IFormFile> files,
       CancellationToken cancellationToken)
    {
        var existingFiles = await personFileService.GetPersonFilesAsync(
          id,
          cancellationToken);

        var hasExistingFiles = existingFiles?.Any() == true;
        var hasNewFiles = files != null && files.Any();

        if (!hasExistingFiles && !hasNewFiles)
            throw new RestApiResponseException("At least one file must be attached.");

        IValidator<UpsertFamilyMemberCommand> validator = new UpsertFamilyMemberCommandValidator(context, excludePersonId: id);

        var validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
        {
            return BadRequest(ValidationErrorFormatter.Format(validationResult));
        }

        var personDetailsRequest = new PersonDetailsCommand
        {
            Basic = request.Basic,
            Identity = request.Identity,
            Address = request.Address,
            Common = request.Common,
        };

        return await HandlePersonUpdateAsync(id, personDetailsRequest, files ?? [], cancellationToken);
    }

    [HttpPut("names")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateLanguageNames(
        [FromBody] UpdatePersonNameCommand request,
        CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest("Request body is required.");

        await personService.UpdateLanguageNamesAsync(request, cancellationToken);

        return NoContent();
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
      [FromQuery] Guid? personId,
      [FromQuery] Language? language,
      CancellationToken cancellationToken)
    {
        var person = await personService.GetPersonDetailByIdAsync(personId, language, cancellationToken);
        return Ok(person);
    }

    [HttpPut("verification-status")]
    public async Task<IActionResult> ChangeVerificationStatus(
        [FromBody] ChangeVerificationStatusCommand request,
        CancellationToken cancellationToken)
    {
        await personService.ChangeVerificationStatusAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{personId:guid}/translations")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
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

    private async Task<IActionResult> HandlePersonUpdateAsync(
        Guid personId,
        PersonDetailsCommand personDetailsRequest,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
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

    [HttpGet("form-data")]
    public async Task<ActionResult<PersonDetailBaseResponse>> GetPersonFormDataById(
         [FromQuery] GetPersonDetailBaseByIdQuery query,
         CancellationToken cancellationToken)
    {
        var result = await personService.GetPersonFormDataByIdAsync(query, cancellationToken);
        return Ok(result);
    }
}
