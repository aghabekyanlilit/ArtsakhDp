using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class PersonRelationshipsController(
    IPersonRelationshipService personRelationshipService, 
    IFileMetadataService fileMetadataService) : ApiControllerBase
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer},{Roles.Coordinator},{Roles.Admin},{Roles.SuperAdmin}")]
    [HttpPost("family-member/attach")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result>> AttachFamilyMember(
         [FromBody] AttachFamilyMemberRequest request, 
         CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.AttachFamilyMemberAsync(request, cancellationToken);
        return Ok(result);
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer}, {Roles.Coordinator},{Roles.Admin},{Roles.SuperAdmin}")]
    [HttpPost("family-member")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result>> AddFamilyMember(
        [FromForm] AddFamilyMemberCommand request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        /*
        if (files == null || files.Count == 0)
            throw new RestApiResponseException("At least one file must be attached.");
            */

        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var result = await personRelationshipService.AddFamilyMemberAsync(request, fileMetadataRequests, cancellationToken);
        return Ok(result);
    }

    [HttpPut("family-member")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result>> UpdateFamilyMemberRelationship(
        [FromForm] UpdateFamilyMemberCommand request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        /*var existingFiles = await personFileService.GetPersonFilesAsync(
            request.ToPersonId,
            cancellationToken);

        var hasExistingFiles = existingFiles?.Any() == true;
        var hasNewFiles = files != null && files.Any();

        if (!hasExistingFiles && !hasNewFiles)
            throw new RestApiResponseException("At least one file must be attached.");*/

        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files ?? []);

        var result = await personRelationshipService.UpdateFamilyMemberAsync(
            request,
            fileMetadataRequests,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("family-member")]
    public async Task<ActionResult<FamilyMemberDetailResponse>> GetFamilyMemberDetailById(
        [FromQuery] GetFamilyMemberDetailByIdQuery request,
        CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.GetFamilyMemberDetailByIdAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPut("relationship-type")]
    public async Task<IActionResult> UpdateRelationshipType(
        [FromBody] UpdateRelationshipTypeCommand request,
        CancellationToken cancellationToken)
    {
        await personRelationshipService.UpdateRelationshipTypeAsync(request, cancellationToken);
        return NoContent();
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpGet("family-heads")]
    public async Task<ActionResult<PaginatedList<FamilyHeadResponse>>> GetFamilyHeads(
        [FromQuery] GetFamilyHeadsByFilterQuery query,
        CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.GetFamilyHeadsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<FamilyPageResponse>> GetFamilyPage([FromQuery] Guid? id, [FromQuery] Language? language, CancellationToken cancellationToken)
    {
        var familyPage = await personRelationshipService.GetFamilyPageAsync(id, language, cancellationToken);
        return Ok(familyPage);
    }


    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Coordinator},{Roles.Admin},{Roles.SuperAdmin}")]
    [HttpDelete("{personRelationshipId:guid}")]
    public async Task<IActionResult> DeletePersonRelationship(Guid personRelationshipId, CancellationToken cancellationToken)
    {
        await personRelationshipService.DeletePersonRelationshipAsync(personRelationshipId, cancellationToken);
        return NoContent();
    }

    [HttpGet("export")]
    public async Task<ActionResult> ExportFamilyHeads([FromQuery] GetFamilyHeadsByFilterQuery query, CancellationToken cancellationToken)
    {
        var stream = await personRelationshipService.ExportFamilyHeadsAsync(query, cancellationToken);

        if (stream == null)
        {
            return NoContent();
        }
        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var fileName = string.Concat(DateTime.Now.ToString(), ".xlsx");
        return File(stream, contentType, fileName);
    }

    [HttpGet("participations")]
    public async Task<ActionResult<List<FamilyParticipationResponse>>> GetPersonFamilyParticipations(
        [FromQuery] Guid? id,
        CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.GetPersonFamilyParticipationsAsync(id, cancellationToken);
        return Ok(result);
    }
}
