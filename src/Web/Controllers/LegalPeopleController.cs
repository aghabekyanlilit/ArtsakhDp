using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.LegalPeople;
using ArtsakhApp.Application.LegalPeople.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class LegalPeopleController(ILegalPersonService legalPersonService) : ApiControllerBase
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = $"{Roles.Customer},{Roles.Coordinator},{Roles.Admin},{Roles.SuperAdmin}")]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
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
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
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
    public async Task<ActionResult<LegalPersonDetailResponse>> GetById(Guid id, Language language, CancellationToken cancellationToken)
    {
        var legalPerson = await legalPersonService.GetByIdAsync(id, language, cancellationToken);
        if (legalPerson == null)
            return NotFound();

        return Ok(legalPerson);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<LegalPersonInfoResponse>>> GetPaginated(
        [FromQuery] GetPaginatedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var result = await legalPersonService.GetPaginatedAsync(query, cancellationToken);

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

    [HttpGet("co-owned")]
    public async Task<ActionResult<List<LegalPersonResponse>>> GetCoOwnedLegalPeople(
        [FromQuery] GetCoOwnedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var legalPeople = await legalPersonService.GetCoOwnedLegalPeopleAsync(query, cancellationToken);

        if (legalPeople == null || legalPeople.Count == 0)
            return NotFound();

        return Ok(legalPeople);
    }

    [HttpGet("family-legal-people")]
    public async Task<ActionResult<List<LegalPersonResponse>>> GetFamilyLegalPeople(
        [FromQuery] GetFamilyLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var result = await legalPersonService.GetFamilyLegalPeopleAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("export")]
    public async Task<ActionResult> ExportLegalPeopleByFilter([FromQuery] GetPaginatedLegalPeopleQuery query, CancellationToken cancellationToken)
    {
        var stream = await legalPersonService.ExportLegalPeopleAsync(query, cancellationToken);

        if (stream == null)
        {
            return NoContent();
        }
        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var fileName = string.Concat(DateTime.Now.ToString(), ".xlsx");
        return File(stream, contentType, fileName);
    }
}
