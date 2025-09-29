using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Responses.Base;
public class LegalPersonBaseResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string? TaxNumber { get; set; }
    public OrganizationType OrganizationType { get; set; }
    public string? RegistrationNumber { get; set; }
    public DateTime? RegistrationDate { get; set; }
    public AddressResponse? Address { get; set; }
    public decimal OwnershipPercentage { get; set; }
    public decimal? LastYearTurnover { get; set; }
    public decimal? AssetsValue { get; set; }
    public decimal? BusinessEstimatedValue { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasRegistryExtractFiles { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public string? OwnerFullName { get; set; }  
    public string? OwnerSocialCard { get; set; }  
    public string Code { get; set; }
}
