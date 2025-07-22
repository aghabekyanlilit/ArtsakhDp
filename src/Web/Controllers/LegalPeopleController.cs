using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Application.LegalPeople;
using ArtsakhApp.Application.LegalPeople.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Web.Controllers;

public class LegalPeopleController(ILegalPersonService legalPersonService) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Guid>> Create(
        [FromBody] CreateLegalPersonCommand request,
        CancellationToken cancellationToken)
    {
        //var registrationCertificateFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(registrationCertificateFiles);
        //var registryExtractsFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(registryExtractFiles);

        //List<CoOwnerWithPercentage> coOwners = new();
        //if (!string.IsNullOrWhiteSpace(request.CoOwnersJson))
        //{
        //    coOwners = JsonSerializer.Deserialize<List<CoOwnerWithPercentage>>(request.CoOwnersJson) ?? [];
        //}

        //var parsedRequest = new ParsedCreateLegalPersonRequest
        //{
        //    Name = request.Name,
        //    TaxNumber = request.TaxNumber,
        //    OrganizationType = request.OrganizationType,
        //    RegistrationNumber = request.RegistrationNumber,
        //    RegistrationDate = request.RegistrationDate,
        //    Address = request.Address,
        //    OwnershipPercentage = request.OwnershipPercentage,
        //    LastYearTurnover = request.LastYearTurnover,
        //    AssetsValue = request.AssetsValue,
        //    BusinessEstimatedValue = request.BusinessEstimatedValue,
        //    CoOwners = coOwners,
        //    RegistrationCertificatesFileRequests = registrationCertificateFileRequests,
        //    RegistryExtractsFileRequests = registryExtractsFileRequests
        //};

        var id = await legalPersonService.CreateAsync(request, cancellationToken);

        return Ok(id);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateLegalPersonCommand request,
        CancellationToken cancellationToken)
    {
        //var registrationCertificateFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(registrationCertificateFiles);
        //var registryExtractsFileRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(ownershipDocumentFiles);

        //List<CoOwnerWithPercentage> coOwners = new();
        //if (!string.IsNullOrWhiteSpace(request.CoOwnersJson))
        //{
        //    coOwners = JsonSerializer.Deserialize<List<CoOwnerWithPercentage>>(request.CoOwnersJson) ?? [];
        //}

        //var parsedRequest = new ParsedUpdateLegalPersonRequest
        //{
        //    Id = request.Id,
        //    Name = request.Name,
        //    TaxNumber = request.TaxNumber,
        //    OrganizationType = request.OrganizationType,
        //    RegistrationNumber = request.RegistrationNumber,
        //    RegistrationDate = request.RegistrationDate,
        //    Address = request.Address,
        //    OwnershipPercentage = request.OwnershipPercentage,
        //    LastYearTurnover = request.LastYearTurnover,
        //    AssetsValue = request.AssetsValue,
        //    BusinessEstimatedValue = request.BusinessEstimatedValue,
        //    CoOwners = coOwners,
        //    DeletedFileMetadataIds = GuidParserHelper.ParseGuids(request.DeletedFileMetadataIds),
        //    RegistrationCertificatesFileRequests = registrationCertificateFileRequests,
        //    RegistryExtractsFileRequests = registryExtractsFileRequests
        //};

        await legalPersonService.UpdateAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MovablePropertyResponse>> GetById(Guid id, Language language, CancellationToken cancellationToken)
    {
        var building = await legalPersonService.GetByIdAsync(id, language, cancellationToken);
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

    [HttpPut("change-status")]
    public async Task<IActionResult> ChangeStatus([FromBody] ChangeVerificationStatusCommand command, CancellationToken cancellationToken)
    {
        await legalPersonService.ChangeStatusAsync(command, cancellationToken);
        return NoContent();
    }
}
