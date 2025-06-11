using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Domain.Common;
using Azure.Core;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class PeopleController(
    IPersonService personService,
    IFileMetadataService fileMetadataService) : ApiControllerBase
{
    // [HttpPost("start-profile")]
    // public async Task<ActionResult<Guid>> StartProfile(
    //     [FromBody] PersonBasicRequest request, 
    //     CancellationToken cancellationToken)
    // {
    //     var id = await personService.StartPersonProfileAsync(request, cancellationToken);
    //     return Ok(id);
    // }

    //[HttpPost("complete-profile")]
    //public async Task<IActionResult> CompleteProfile(
    //    [FromForm] PersonExtendedRequest request,
    //    List<IFormFile> files,
    //    CancellationToken cancellationToken)
    //{
    //    var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

    //    await personService.CompletePersonProfileAsync(request, fileMetadataRequests, cancellationToken);
    //    return Ok();
    //}

    //[HttpPost]
    //public async Task<ActionResult<Guid>> Create([FromBody] FullPersonRequest request, CancellationToken cancellationToken)
    //{
    //    var id = await _personService.CreatePersonAsync(request, cancellationToken);
    //    return Ok(id);
    //}

    [HttpPut]
    public async Task<IActionResult> UpdatePerson(
        Guid id,
        [FromForm] PersonDetailsRequest personDetailsRequest,
        [FromForm] string deletedFileRequests,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var deletedFileIds = GuidParserHelper.ParseGuids(deletedFileRequests);
        var createFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var personUpdateRequest = new UpdatePersonRequest
        {
            Id = id,
            PersonDetailsRequest = personDetailsRequest,
            DeletedFileMetadataIds = deletedFileIds,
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
    public async Task<ActionResult<PersonDetailResponse>> GetBySocialCard(
        [FromQuery] GetPersonBySocialCardRequest request, CancellationToken cancellationToken)
    {
        var person = await personService.GetBySocialCardAsync(request, cancellationToken);
        return person is null ? NotFound() : Ok(person);
    }

    [HttpGet("{personId:guid}")]
    public async Task<ActionResult<PersonDetailResponse>> GetById(
      Guid personId, CancellationToken cancellationToken)
    {
        var person = await personService.GetPersonDetailByIdAsync(personId, cancellationToken);
        return Ok(person);
    }

    [HttpGet("by-social-card/name")]
    public async Task<ActionResult<PersonNameResponse>> GetNameBySocialCardAsync(
        [FromQuery] GetPersonBySocialCardRequest request, CancellationToken cancellationToken)
    {
        var result = await personService.GetNameBySocialCardAsync(request, cancellationToken);
        if (result == null) return NotFound();
        return Ok(result);
    }
}
