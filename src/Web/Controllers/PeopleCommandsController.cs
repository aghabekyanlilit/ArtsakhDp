using ArtsakhApp.Application._Common.Attributes;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People.Commands;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.PersonMerge;
using ArtsakhApp.Domain._Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class PeopleCommandsController(
    IPersonCommandService personCommandService,
    IPersonMergeService personMergeService,
    IFileMetadataService fileMetadataService,
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    [HttpPost("self-merge")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> SelfMerge([FromBody] string socialCard, [FromQuery] Guid? personId, CancellationToken cancellationToken)
    {
        var mergedPersonId = await personMergeService.SelfMergeAsync(socialCard, personId, cancellationToken);
        return Ok(mergedPersonId);
    }

    [HttpPost("complete-profile")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteProfile(
        Guid? id,
        [FromForm] PersonExtendedCommand request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var personId = id ?? currentUserService.PersonId;

        if (personId == null)
        {
            return BadRequest("Current user does not have an associated person profile.");
        }

        /*if (files.Count == 0)
            throw new RestApiResponseException("At least one file must be attached.");*/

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

        return await ValidateAndUpdatePersonAsync(
            personId.Value,
            personDetailsRequest,
            files,
            new PersonDetailsCommandValidator(context, excludePersonId: personId),
            x => x,
            cancellationToken
        );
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
        return await ValidateAndUpdatePersonAsync(
            id,
            request,
            files,
            new UpsertFamilyMemberCommandValidator(context, excludePersonId: id),
            x => x.ToPersonDetails(),
            cancellationToken
        );
    }

    [HttpPut("names")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateLanguageNames(
        [FromBody] UpdatePersonNameCommand request,
        CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest("Request body is required.");

        await personCommandService.UpdateLanguageNamesAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpPut("verification-status")]
    public async Task<IActionResult> ChangeVerificationStatus(
        [FromBody] ChangeVerificationStatusCommand request,
        CancellationToken cancellationToken)
    {
        await personCommandService.ChangeVerificationStatusAsync(request, cancellationToken);
        return NoContent();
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

        await personCommandService.UpdatePersonAsync(personUpdateRequest, cancellationToken);

        return NoContent();
    }

    /*private async Task EnsureAtLeastOneFileAsync(Guid personId, List<IFormFile> files, CancellationToken cancellationToken)
    {
        /*var existingFiles = await personFileService.GetPersonFilesAsync(personId, cancellationToken);
        if (!(existingFiles?.Any() == true || files?.Any() == true))
            throw new RestApiResponseException("At least one file must be attached.");#1#
    }*/

    private async Task<IActionResult> ValidateAndUpdatePersonAsync<TCommand>(
        Guid personId,
        TCommand request,
        List<IFormFile> files,
        IValidator<TCommand> validator,
        Func<TCommand, PersonDetailsCommand> mapToPersonDetails,
        CancellationToken cancellationToken)
    {
        //  await EnsureAtLeastOneFileAsync(personId, files, cancellationToken);

        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
            return BadRequest(ValidationErrorFormatter.Format(validationResult));

        var personDetails = mapToPersonDetails(request);
        return await HandlePersonUpdateAsync(personId, personDetails, files ?? new List<IFormFile>(), cancellationToken);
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

        await personCommandService.UpsertPersonTranslationsAsync(command, cancellationToken);

        return NoContent();
    }
}
