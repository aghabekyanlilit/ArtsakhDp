using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Buildings.Responses;
using ArtsakhApp.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.Lands;
using ArtsakhApp.Application.Lands.Models;
using ArtsakhApp.Application.Lands.Responses;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.Buildings.Models;
using ArtsakhApp.Application.Buildings;

namespace ArtsakhApp.Web.Controllers;

public class LandsController(ILandService landService, IFileMetadataService fileMetadataService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromForm] CreateLandRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var parsedRequest = new ParsedCreateLandRequest
        {
            LandType = request.LandType,
            Address = request.Address,
            Area = request.Area,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            FileMetadataRequests = fileMetadataRequests
        };

        var id = await landService.CreateAsync(parsedRequest, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
       [FromForm] UpdateLandRequest request,
       List<IFormFile> files,
       CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var parsedRequest = new ParsedUpdateLandRequest
        {
            Id = request.Id,
            LandType = request.LandType,
            Address = request.Address,
            Area = request.Area,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
            FileMetadataRequests = fileMetadataRequests
        };

        await landService.UpdateAsync(parsedRequest, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BuildingResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var building = await landService.GetByIdAsync(id, cancellationToken);
        if (building == null)
            return NotFound();

        return Ok(building);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<LandResponse>>> GetPaginated(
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
}
