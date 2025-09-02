using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Queries;
public class GetPaginatedLegalPeopleQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? TaxNumber { get; set; }
    public OrganizationType? OrganizationType { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? RegistrationDateStart { get; set; }
    public string? RegistrationDateEnd { get; set; }
    public decimal? MinOwnershipPercentage { get; set; }
    public decimal? MaxOwnershipPercentage { get; set; }
    public Guid? RepublicId { get; set; }
    public Guid? ProvinceId { get; set; }
    public Guid? CommunityId { get; set; }
    public string? StreetAndNumber { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
}
