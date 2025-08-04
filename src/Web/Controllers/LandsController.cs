using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.Lands;
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Web.Controllers;

public class LandsController(ILandService landService) : ApiControllerBase
{
    [HttpPost]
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
    public async Task<ActionResult<LandResponse>> GetById(Guid id, Language language, CancellationToken cancellationToken)
    {
        var building = await landService.GetByIdAsync(id, language, cancellationToken);
        if (building == null)
            return NotFound();

        return Ok(building);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<LandInfoResponse>>> GetPaginated(
        [FromQuery] GetPaginatedLandsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await landService.GetAllPaginatedAsync(query, cancellationToken);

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
}
