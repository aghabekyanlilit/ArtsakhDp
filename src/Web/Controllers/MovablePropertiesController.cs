using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.MovableProperties;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.MovableProperties.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Lands;

namespace ArtsakhApp.Web.Controllers;

public class MovablePropertiesController(IMovablePropertyService movablePropertyService, IFileMetadataService fileMetadataService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromForm] CreateMovablePropertyCommand request,
        List<IFormFile> technicalPassportFiles,
        List<IFormFile> ownershipDocumentFiles,
        CancellationToken cancellationToken)
    {
        var technicalPassportFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(technicalPassportFiles);
        var ownershipDocumentFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(ownershipDocumentFiles);

        var parsedRequest = new ParsedCreateMovablePropertyRequest
        {
            Type = request.Type,
            Brand = request.Brand,
            BodyType = request.BodyType,
            ReleaseDate = request.ReleaseDate,
            VinCode = request.VinCode,
            RegistrationNumber = request.RegistrationNumber,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            TechnicalPassportFileRequests = technicalPassportFileRequests,
            OwnershipDocumentFileRequests = ownershipDocumentFileRequests,
        };

        var id = await movablePropertyService.CreateAsync(parsedRequest, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromForm] UpdateMovablePropertyCommand request,
        List<IFormFile> technicalPassportFiles,
        List<IFormFile> ownershipDocumentFiles,
        CancellationToken cancellationToken)
    {
        var technicalPassportFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(technicalPassportFiles);
        var ownershipDocumentFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(ownershipDocumentFiles);

        var parsedRequest = new ParsedUpdateMovablePropertyRequest
        {
            Id = request.Id,
            Type = request.Type,
            Brand = request.Brand,
            BodyType = request.BodyType,
            ReleaseDate = request.ReleaseDate,
            VinCode = request.VinCode,
            RegistrationNumber = request.RegistrationNumber,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
            TechnicalPassportFileRequests = technicalPassportFileRequests,
            OwnershipDocumentFileRequests = ownershipDocumentFileRequests,
        };

        await movablePropertyService.UpdateAsync(parsedRequest, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MovablePropertyResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var movableProperty = await movablePropertyService.GetByIdAsync(id, cancellationToken);
        if (movableProperty == null)
            return NotFound();

        return Ok(movableProperty);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<MovablePropertyResponse>>> GetPaginated(
        [FromQuery] PaginatedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await movablePropertyService.GetAllPaginatedAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("user-movable-properties")]
    public async Task<ActionResult<List<MovablePropertyResponse>>> GetUserMovableProperties(
    [FromQuery] GetUserMovablePropertiesQuery query,
    CancellationToken cancellationToken)
    {
        var result = await movablePropertyService.GetUserMovablePropertiesAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpPut("change-status")]
    public async Task<IActionResult> ChangeStatus([FromBody] ChangeVerificationStatusCommand command, CancellationToken cancellationToken)
    {
        await movablePropertyService.ChangeStatusAsync(command, cancellationToken);
        return NoContent();
    }
}
