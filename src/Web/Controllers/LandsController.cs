using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Lands;
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class LandsController(ILandService landService) : ApiControllerBase
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer},{Roles.Coordinator},{Roles.Admin},{Roles.SuperAdmin}")]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateLandCommand request,
        CancellationToken cancellationToken)
    {
        //var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        //var parsedRequest = new ParsedCreateLandRequest
        //{
        //    LandType = request.LandType,
        //    Address = request.Address,
        //    Area = request.Area,
        //    CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
        //    FileMetadataRequests = fileMetadataRequests
        //};

        var id = await landService.CreateAsync(request, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
       [FromBody] UpdateLandCommand request,
       CancellationToken cancellationToken)
    {
        //var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        //var parsedRequest = new ParsedUpdateLandRequest
        //{
        //    Id = request.Id,
        //    LandType = request.LandType,
        //    Address = request.Address,
        //    Area = request.Area,
        //    CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
        //    DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
        //    FileMetadataRequests = fileMetadataRequests
        //};

        await landService.UpdateAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LandDetailResponse>> GetById(Guid id, Language language, CancellationToken cancellationToken)
    {
        var land = await landService.GetByIdAsync(id, language, cancellationToken);
        if (land == null)
            return NotFound();

        return Ok(land);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<LandInfoResponse>>> GetPaginated(
        [FromQuery] GetPaginatedLandsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await landService.GetPaginatedAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("user-lands")]
    public async Task<ActionResult<List<LandResponse>>> GetUserLands(
    [FromQuery] GetUserLandsQuery query,
    CancellationToken cancellationToken)
    {
        var result = await landService.GetUserLandsAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpPut("change-status")]
    public async Task<IActionResult> ChangeStatus([FromBody] ChangeVerificationStatusCommand command, CancellationToken cancellationToken)
    {
        await landService.ChangeStatusAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("co-owned")]
    public async Task<ActionResult<List<LandResponse>>> GetCoOwnedLands(
       [FromQuery] GetCoOwnedLandsQuery query,
       CancellationToken cancellationToken)
    {
        var lands = await landService.GetCoOwnedLandsAsync(query, cancellationToken);

        if (lands == null || lands.Count == 0)
            return NotFound();

        return Ok(lands);
    }

    [HttpGet("family-lands")]
    public async Task<ActionResult<List<LandResponse>>> GetFamilyLands(
          [FromQuery] GetFamilyLandsQuery query,
          CancellationToken cancellationToken)
    {
        var result = await landService.GetFamilyLandsAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("export")]
    public async Task<ActionResult> ExportLandsByFilter([FromQuery] GetPaginatedLandsQuery query, CancellationToken cancellationToken)
    {
        var stream = await landService.ExportLandsAsync(query, cancellationToken);

        if (stream == null)
        {
            return NoContent();
        }
        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var fileName = string.Concat(DateTime.Now.ToString(), ".xlsx");
        return File(stream, contentType, fileName);
    }
}
