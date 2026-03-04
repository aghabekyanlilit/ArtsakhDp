using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Buildings;
using ArtsakhApp.Application.Buildings.Models.Commands;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class BuildingsController(IBuildingService buildingService) : ApiControllerBase
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer},{Roles.Coordinator},{Roles.Admin},{Roles.SuperAdmin}")]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateBuildingCommand request,
        CancellationToken cancellationToken)
    {
        //var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        //var parsedRequest = new ParsedCreateBuildingRequest
        //{
        //    BuildingType = request.BuildingType,
        //    Area = request.Area,
        //    RegistrationAddress = request.RegistrationAddress,
        //    CertificateNumber = request.CertificateNumber,
        //    CertificateDetails = request.CertificateDetails,
        //    CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
        //    FileMetadataRequests = fileMetadataRequests
        //};

        var id = await buildingService.CreateBuildingAsync(request, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateBuildingCommand request,
        CancellationToken cancellationToken)
    {
        //var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        //var parsedRequest = new ParsedUpdateBuildingRequest
        //{
        //    Id = request.Id,
        //    BuildingType = request.BuildingType,
        //    Area = request.Area,
        //    RegistrationAddress = request.RegistrationAddress,
        //    CertificateNumber = request.CertificateNumber,
        //    CertificateDetails = request.CertificateDetails,
        //    CoOwnerIds = GuidParserHelper.ParseGuids(request.CoOwnerIds),
        //    DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
        //    FileMetadataRequests = fileMetadataRequests
        //};

        await buildingService.UpdateBuildingAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BuildingDetailResponse>> GetById(Guid id, Language language, CancellationToken cancellationToken)
    {
        var building = await buildingService.GetByIdAsync(id, language, cancellationToken);
        if (building == null)
            return NotFound();

        return Ok(building);
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpGet]
    public async Task<ActionResult<PaginatedList<BuildingInfoResponse>>> GetPaginated(
        [FromQuery] GetPaginatedBuildingsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await buildingService.GetPaginatedAsync(query, cancellationToken);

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

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpPut("change-status")]
    public async Task<IActionResult> ChangeStatus([FromBody] ChangeVerificationStatusCommand command, CancellationToken cancellationToken)
    {
        await buildingService.ChangeStatusAsync(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("co-owned")]
    public async Task<ActionResult<List<BuildingResponse>>> GetCoOwnedBuildings(
       [FromQuery] GetCoOwnedBuildingsQuery query,
       CancellationToken cancellationToken)
    {
        var buildings = await buildingService.GetCoOwnedBuildingsAsync(query, cancellationToken);

        if (buildings == null || buildings.Count == 0)
            return NotFound();

        return Ok(buildings);
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpGet("family-buildings")]
    public async Task<ActionResult<List<BuildingResponse>>> GetFamilyBuildings(
        [FromQuery] GetFamilyBuildingsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await buildingService.GetFamilyBuildingsAsync(query, cancellationToken);

        return Ok(result);
    }

    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
    [HttpGet("export")]
    public async Task<ActionResult> ExportBuildingsByFilter([FromQuery] GetPaginatedBuildingsQuery query, CancellationToken cancellationToken)
    {
        var stream = await buildingService.ExportBuildingsAsync(query, cancellationToken);

        if (stream == null)
        {
            return NoContent();
        }

        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var fileName = string.Concat(DateTime.Now.ToString(), ".xlsx");
        return File(stream, contentType, fileName);
    }
}
