using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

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
    public async Task<ActionResult<List<FamilyMemberResponse>>> GetFamilyMembers(CancellationToken cancellationToken)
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

    [HttpGet("family-heads")]
    public async Task<ActionResult<PaginatedList<FamilyHeadResponse>>> GetFamilyHeads(
        [FromQuery] GetFamilyHeadsByFilterQuery query,
        CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.GetFamilyHeadsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<FamilyPageResponse>> GetFamilyPage([FromQuery] Guid? id, CancellationToken cancellationToken)
    {
        var familyPage = await personRelationshipService.GetFamilyPageAsync(id, cancellationToken);
        return Ok(familyPage);
    }
}
