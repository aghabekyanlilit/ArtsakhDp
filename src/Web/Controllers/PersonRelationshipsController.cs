using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.PersonRelationships.Models;
using ArtsakhApp.Application.PersonRelationships;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People.Responses;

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
        [FromForm] AddFamilyMemberRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var result = await personRelationshipService.AddFamilyMemberAsync(request, fileMetadataRequests, cancellationToken);
        return Ok(result);
    }

    [HttpGet("family-members")]
    public async Task<ActionResult<List<MiniPersonInfoResponse>>> GetFamilyMembers(CancellationToken cancellationToken)
    {
        var result = await personRelationshipService.GetFamilyMembersAsync(cancellationToken);
        return Ok(result);
    }
}
