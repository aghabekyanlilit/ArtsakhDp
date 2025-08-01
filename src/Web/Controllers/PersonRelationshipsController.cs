using ArtsakhApp.Application.PersonRelationships;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Web.Controllers;

public class PersonRelationshipsController(IPersonRelationshipService personRelationshipService, IFileMetadataService fileMetadataService) : ApiControllerBase
{
    [HttpPost("family-member/attach")]
    public async Task<ActionResult<Result>> AttachFamilyMember(
         [FromBody] AttachFamilyMemberRequest request, CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.AttachFamilyMemberAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("family-member")]
    public async Task<ActionResult<Result>> AddFamilyMember(
        [FromForm] AddFamilyMemberCommand request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var result = await personRelationshipService.AddFamilyMemberAsync(request, fileMetadataRequests, cancellationToken);
        return Ok(result);
    }

    [HttpPut("family-member")]
    public async Task<ActionResult<Result>> UpdateFamilyMember(
        [FromForm] UpdateFamilyMemberCommand request,
        [FromForm] string deletedFileRequests,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var result = await personRelationshipService.UpdateFamilyMemberAsync(
            request,
            GuidParserHelper.ParseGuids(deletedFileRequests),
            fileMetadataRequests,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("family-members")]
    public async Task<ActionResult<List<MiniPersonInfoResponse>>> GetFamilyMembers(CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.GetFamilyMembersAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("family-member/{toPersonId}")]
    public async Task<ActionResult<FamilyMemberDetailResponse>> GetFamilyMemberDetailById(
        Guid toPersonId,
        [FromQuery] Language? lang,
        CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.GetFamilyMemberDetailByIdAsync(toPersonId, lang, cancellationToken);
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
}
