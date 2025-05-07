using ArtsakhApp.Application.FileBases;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Web.Controllers.Base;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class PeopleController : ApiBaseController
{
    private readonly IPersonService _personService;
    private readonly IFileBaseService _fileBaseService;

    public PeopleController(IPersonService personService, IFileBaseService fileBaseService)
    {
        _personService = personService;
        _fileBaseService = fileBaseService;
    }

    [HttpPost("start-profile")]
    public async Task<ActionResult<Guid>> StartProfile(
        [FromBody] PersonBasicRequest request, 
        CancellationToken cancellationToken)
    {
        var id = await _personService.StartPersonProfileAsync(request, cancellationToken);
        return Ok(id);
    }

    [HttpPost("complete-profile")]
    public async Task<IActionResult> CompleteProfile(
        [FromForm] PersonExtendedRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileBaseRequests = _fileBaseService.PrepareFileBaseRequests(files);

        await _personService.CompletePersonProfileAsync(request, fileBaseRequests, cancellationToken);
        return Ok();
    }

    //[HttpPost]
    //public async Task<ActionResult<Guid>> Create([FromBody] FullPersonRequest request, CancellationToken cancellationToken)
    //{
    //    var id = await _personService.CreatePersonAsync(request, cancellationToken);
    //    return Ok(id);
    //}

    [HttpGet("by-social-card/{socialCard}")]
    public async Task<ActionResult<PersonResponse>> GetBySocialCard(
        string socialCard, CancellationToken cancellationToken)
    {
        var person = await _personService.GetBySocialCardAsync(socialCard, cancellationToken);
        return person is null ? NotFound() : Ok(person);
    }

    [HttpGet("by-identifier-number/{identifierNumber}")]
    public async Task<ActionResult<PersonResponse>> GetByIdentifierNumber(
        string identifierNumber, CancellationToken cancellationToken)
    {
        var person = await _personService.GetByIdentifierNumberAsync(identifierNumber, cancellationToken);
        return person is null ? NotFound() : Ok(person);
    }
}
