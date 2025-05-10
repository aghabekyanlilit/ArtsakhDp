using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.PersonRelationships.Models;
using ArtsakhApp.Application.PersonRelationships;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.FileBases;
using ArtsakhApp.Domain.Common;

namespace ArtsakhApp.Web.Controllers;

public class PersonRelationshipsController : ApiControllerBase
{
    private readonly IPersonRelationshipService _personRelationshipService;
    private readonly IFileMetadataService _fileMetadataService;

    public PersonRelationshipsController(IPersonRelationshipService personRelationshipService, IFileMetadataService fileMetadataService)
    {
        _personRelationshipService = personRelationshipService;
        _fileMetadataService = fileMetadataService;
    }

    [HttpPost("family-member/attach")]
    public async Task<ActionResult<Result>> AttachFamilyMember(
         [FromBody] AttachFamilyMemberRequest request, CancellationToken cancellationToken)
    {
        var result = await _personRelationshipService.AttachFamilyMemberAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("family-member")]
    public async Task<ActionResult<Result>> AddFamilyMember(
        [FromBody] AddFamilyMemberRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileBaseRequests = _fileMetadataService.PrepareFileBaseRequests(files);

        var result = await _personRelationshipService.AddFamilyMemberAsync(request, fileBaseRequests, cancellationToken);
        return Ok(result);
    }
}
