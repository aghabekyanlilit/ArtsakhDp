using ArtsakhApp.Application.Buildings.Models;
using ArtsakhApp.Application.Buildings;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Buildings.Responses;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using ArtsakhApp.Application.FileMetadataEntries;

namespace ArtsakhApp.Web.Controllers;

//[Authorize]
public class BuildingsController(IBuildingService buildingService, IFileMetadataService fileMetadataService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromForm] CreateBuildingRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var parsedRequest = new ParsedCreateBuildingRequest
        {
            BuildingType = request.BuildingType,
            Area = request.Area,
            RegistrationAddress = request.RegistrationAddress,
            CertificateNumber = request.CertificateNumber,
            CertificateDetails = request.CertificateDetails,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            FileMetadataRequests = fileMetadataRequests
        };

        var id = await buildingService.CreateBuildingAsync(parsedRequest, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromForm] UpdateBuildingRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        var parsedRequest = new ParsedUpdateBuildingRequest
        {
            Id = request.Id,
            BuildingType = request.BuildingType,
            Area = request.Area,
            RegistrationAddress = request.RegistrationAddress,
            CertificateNumber = request.CertificateNumber,
            CertificateDetails = request.CertificateDetails,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
            FileMetadataRequests = fileMetadataRequests
        };

        await buildingService.UpdateBuildingAsync(parsedRequest, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BuildingResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var building = await buildingService.GetByIdAsync(id, cancellationToken);
        if (building == null)
            return NotFound();

        return Ok(building);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<BuildingResponse>>> GetPaginated(
        [FromQuery] GetPaginatedBuildingsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await buildingService.GetAllPaginatedAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("user-buildings")]
    public async Task<ActionResult<List<BuildingResponse>>> GetUserBuildings(
      [FromQuery] GetUserBuildingsQuery query,
      CancellationToken cancellationToken)
    {
        var result = await buildingService.GetUserBuildingsAsync(query, cancellationToken);

        return Ok(result);
    }
}
