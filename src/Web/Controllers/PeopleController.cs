using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class PeopleController(IPersonService personService) : ApiControllerBase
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

    [HttpPut("names")]
    public async Task<IActionResult> UpdateLanguageNames([FromBody] UpdatePersonNameRequest request, CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest("Request body is required.");

        await personService.UpdateLanguageNamesAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpGet("by-social-card/{socialCard}")]
    public async Task<ActionResult<PersonResponse>> GetBySocialCard(
        string socialCard, CancellationToken cancellationToken)
    {
        var person = await personService.GetBySocialCardAsync(socialCard, cancellationToken);
        return person is null ? NotFound() : Ok(person);
    }

    [HttpGet("by-identifier-number/{identifierNumber}")]
    public async Task<ActionResult<PersonResponse>> GetByIdentifierNumber(
        string identifierNumber, CancellationToken cancellationToken)
    {
        var person = await personService.GetByIdentifierNumberAsync(identifierNumber, cancellationToken);
        return person is null ? NotFound() : Ok(person);
    }

    [HttpGet("{personId:guid}")]
    public async Task<ActionResult<PersonDetailResponse>> GetById(
      Guid personId, CancellationToken cancellationToken)
    {
        var person = await personService.GetPersonDetailByIdAsync(personId, cancellationToken);
        return Ok(person);
    }
}
