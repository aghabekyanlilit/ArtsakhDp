using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.PersonRelationships.Models;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Web.Controllers.Base;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.FileBases;

namespace ArtsakhApp.Web.Controllers;

public class PersonRelationshipsController : ApiBaseController
{
    private readonly IPersonRelationshipService _personRelationshipService;
    private readonly IFileBaseService _fileBaseService;

    public PersonRelationshipsController(IPersonRelationshipService personRelationshipService, IFileBaseService fileBaseService)
    {
        _personRelationshipService = personRelationshipService;
        _fileBaseService = fileBaseService;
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
        var fileBaseRequests = _fileBaseService.PrepareFileBaseRequests(files);

        var result = await _personRelationshipService.AddFamilyMemberAsync(request, fileBaseRequests, cancellationToken);
        return Ok(result);
    }
}
