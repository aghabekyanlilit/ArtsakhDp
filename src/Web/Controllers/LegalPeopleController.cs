using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.MovableProperties.Responses;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.LegalPeople;
using ArtsakhApp.Application.LegalPeople.Models;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Application.FileMetadataEntries;
using System.Text.Json;
using ArtsakhApp.Application.AssetCoOwnerships.Models;
using ArtsakhApp.Application.Lands.Models;
using ArtsakhApp.Application.Lands.Responses;
using ArtsakhApp.Application.Lands;
using ArtsakhApp.Application.LegalPeople.Responses;

namespace ArtsakhApp.Web.Controllers;

public class LegalPeopleController(ILegalPersonService legalPersonService, IFileMetadataService fileMetadataService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromForm] CreateLegalPersonRequest request,
        List<IFormFile> registrationCertificateFiles,
        List<IFormFile> registryExtractFiles,
        CancellationToken cancellationToken)
    {
        var registrationCertificateFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(registrationCertificateFiles);
        var registryExtractsFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(registryExtractFiles);

        List<CoOwnerWithPercentage> coOwners = new();
        if (!string.IsNullOrWhiteSpace(request.CoOwnersJson))
        {
            coOwners = JsonSerializer.Deserialize<List<CoOwnerWithPercentage>>(request.CoOwnersJson) ?? [];
        }

        var parsedRequest = new ParsedCreateLegalPersonRequest
        {
            Name = request.Name,
            TaxNumber = request.TaxNumber,
            OrganizationType = request.OrganizationType,
            RegistrationNumber = request.RegistrationNumber,
            RegistrationDate = request.RegistrationDate,
            Address = request.Address,
            OwnershipPercentage = request.OwnershipPercentage,
            LastYearTurnover = request.LastYearTurnover,
            AssetsValue = request.AssetsValue,
            BusinessEstimatedValue = request.BusinessEstimatedValue,
            CoOwners = coOwners,
            RegistrationCertificatesFileRequests = registrationCertificateFileRequests,
            RegistryExtractsFileRequests = registryExtractsFileRequests
        };

        var id = await legalPersonService.CreateAsync(parsedRequest, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromForm] UpdateLegalPersonRequest request,
        List<IFormFile> registrationCertificateFiles,
        List<IFormFile> ownershipDocumentFiles,
        CancellationToken cancellationToken)
    {
        var registrationCertificateFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(registrationCertificateFiles);
        var registryExtractsFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(ownershipDocumentFiles);

        List<CoOwnerWithPercentage> coOwners = new();
        if (!string.IsNullOrWhiteSpace(request.CoOwnersJson))
        {
            coOwners = JsonSerializer.Deserialize<List<CoOwnerWithPercentage>>(request.CoOwnersJson) ?? [];
        }

        var parsedRequest = new ParsedUpdateLegalPersonRequest
        {
            Id = request.Id,
            Name = request.Name,
            TaxNumber = request.TaxNumber,
            OrganizationType = request.OrganizationType,
            RegistrationNumber = request.RegistrationNumber,
            RegistrationDate = request.RegistrationDate,
            Address = request.Address,
            OwnershipPercentage = request.OwnershipPercentage,
            LastYearTurnover = request.LastYearTurnover,
            AssetsValue = request.AssetsValue,
            BusinessEstimatedValue = request.BusinessEstimatedValue,
            CoOwners = coOwners,
            DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
            RegistrationCertificatesFileRequests = registrationCertificateFileRequests,
            RegistryExtractsFileRequests = registryExtractsFileRequests
        };

        await legalPersonService.UpdateAsync(parsedRequest, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MovablePropertyResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var building = await legalPersonService.GetByIdAsync(id, cancellationToken);
        if (building == null)
            return NotFound();

        return Ok(building);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<MovablePropertyResponse>>> GetPaginated(
        [FromQuery] GetPaginatedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var result = await legalPersonService.GetAllPaginatedAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("user-legal-people")]
    public async Task<ActionResult<List<LegalPersonResponse>>> GetUserLegalPeople(
        [FromQuery] GetUserLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var result = await legalPersonService.GetUserLegalPeopleAsync(query, cancellationToken);

        return Ok(result);
    }
}
