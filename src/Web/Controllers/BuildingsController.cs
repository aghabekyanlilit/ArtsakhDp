using ArtsakhApp.Application.Buildings.Models;
using ArtsakhApp.Application.Buildings;
using ArtsakhApp.Application.FileBases;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Buildings.Responses;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Web.Controllers.Base;

namespace ArtsakhApp.Web.Controllers;

public class BuildingsController : ApiBaseController
{
    private readonly IBuildingService _buildingService;
    private readonly IFileBaseService _fileBaseService;

    public BuildingsController(IBuildingService buildingService, IFileBaseService fileBaseService)
    {
        _buildingService = buildingService;
        _fileBaseService = fileBaseService;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromForm] CreateBuildingRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileBaseRequests = _fileBaseService.PrepareFileBaseRequests(files);

        var parsedRequest = new ParsedCreateBuildingRequest
        {
            BuildingType = request.BuildingType,
            Area = request.Area,
            RegistrationAddress = request.RegistrationAddress,
            CertificateNumber = request.CertificateNumber,
            CertificateDetails = request.CertificateDetails,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            FileBaseRequests = fileBaseRequests
        };

        var id = await _buildingService.CreateBuildingAsync(parsedRequest, cancellationToken);

        return Ok(id);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BuildingResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var building = await _buildingService.GetByIdAsync(id, cancellationToken);
        if (building == null)
            return NotFound();

        return Ok(building);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<BuildingResponse>>> GetPaginated(
        [FromQuery] PaginatedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _buildingService.GetAllPaginatedAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromForm] UpdateBuildingRequest request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileBaseRequests = _fileBaseService.PrepareFileBaseRequests(files);

        var parsedRequest = new ParsedUpdateBuildingRequest
        {
            Id = request.Id,
            BuildingType = request.BuildingType,
            Area = request.Area,
            RegistrationAddress = request.RegistrationAddress,
            CertificateNumber = request.CertificateNumber,
            CertificateDetails = request.CertificateDetails,
            CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
            DeletedFileBaseIds = GuidParserHelper.ParseGuids(request.DeletedFileBaseIds),
            FileBaseRequests = fileBaseRequests
        };

        await _buildingService.UpdateBuildingAsync(parsedRequest, cancellationToken);

        return NoContent();
    }
}
