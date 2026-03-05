using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.MovableProperties;
using ArtsakhApp.Application.MovableProperties.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class MovablePropertiesController(IMovablePropertyService movablePropertyService) : ApiControllerBase
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer},{Roles.Coordinator},{Roles.Admin},{Roles.SuperAdmin}")]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateMovablePropertyCommand request,
        CancellationToken cancellationToken)
    {
        //var technicalPassportFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(technicalPassportFiles);
        //var ownershipDocumentFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(ownershipDocumentFiles);

        //var parsedRequest = new ParsedCreateMovablePropertyRequest
        //{
        //    Type = request.Type,
        //    Brand = request.Brand,
        //    BodyType = request.BodyType,
        //    ReleaseDate = request.ReleaseDate,
        //    VinCode = request.VinCode,
        //    RegistrationNumber = request.RegistrationNumber,
        //    CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
        //    TechnicalPassportFileRequests = technicalPassportFileRequests,
        //    OwnershipDocumentFileRequests = ownershipDocumentFileRequests,
        //};

        var id = await movablePropertyService.CreateAsync(request, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateMovablePropertyCommand request,
        CancellationToken cancellationToken)
    {
        //var technicalPassportFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(technicalPassportFiles);
        //var ownershipDocumentFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(ownershipDocumentFiles);

        //var parsedRequest = new ParsedUpdateMovablePropertyRequest
        //{
        //    Id = request.Id,
        //    Type = request.Type,
        //    Brand = request.Brand,
        //    BodyType = request.BodyType,
        //    ReleaseDate = request.ReleaseDate,
        //    VinCode = request.VinCode,
        //    RegistrationNumber = request.RegistrationNumber,
        //    CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
        //    DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
        //    TechnicalPassportFileRequests = technicalPassportFileRequests,
        //    OwnershipDocumentFileRequests = ownershipDocumentFileRequests,
        //};

        await movablePropertyService.UpdateAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MovablePropertyDetailResponse>> GetById(Guid id, Language language, CancellationToken cancellationToken)
    {
        var movableProperty = await movablePropertyService.GetByIdAsync(id, language, cancellationToken);
        if (movableProperty == null)
            return NotFound();

        return Ok(movableProperty);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<MovablePropertyInfoResponse>>> GetPaginated(
        [FromQuery] GetPaginatedMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await movablePropertyService.GetPaginatedAsync(query, cancellationToken);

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

    [HttpGet("co-owned")]
    public async Task<ActionResult<List<MovablePropertyResponse>>> GetCoOwnedMovableProperties(
         [FromQuery] GetCoOwnedMovablePropertiesQuery query,
         CancellationToken cancellationToken)
    {
        var movableProperties = await movablePropertyService.GetCoOwnedMovablePropertiesAsync(query, cancellationToken);

        if (movableProperties == null || movableProperties.Count == 0)
            return NotFound();

        return Ok(movableProperties);
    }

    [HttpGet("family-movable-properties")]
    public async Task<ActionResult<List<MovablePropertyResponse>>> GetFamilyMovableProperties(
         [FromQuery] GetFamilyMovablePropertiesQuery query,
         CancellationToken cancellationToken)
    {
        var result = await movablePropertyService.GetFamilyMovablePropertiesAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("export")]
    public async Task<ActionResult> ExportMovablePropertiesByFilter([FromQuery] GetPaginatedMovablePropertiesQuery query, CancellationToken cancellationToken)
    {
        var stream = await movablePropertyService.ExportMovablePropertiesAsync(query, cancellationToken);

        if (stream == null)
        {
            return NoContent();
        }
        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var fileName = string.Concat(DateTime.Now.ToString(), ".xlsx");
        return File(stream, contentType, fileName);
    }
}
