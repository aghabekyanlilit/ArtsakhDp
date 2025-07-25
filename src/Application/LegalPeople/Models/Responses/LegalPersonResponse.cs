using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Responses;
public class LegalPersonResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string TaxNumber { get; set; }
    public OrganizationType OrganizationType { get; set; }
    public string RegistrationNumber { get; set; }
    public DateTime RegistrationDate { get; set; }
    public AddressResponse? Address { get; set; }
    public decimal OwnershipPercentage { get; set; }
    public decimal? LastYearTurnover { get; set; }
    public decimal? AssetsValue { get; set; }
    public decimal? BusinessEstimatedValue { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasRegistryExtractFiles { get; set; }
   // public List<FileMetadataResponse> RegistrationCertificatesFiles { get; set; }
   // public List<FileMetadataResponse> RegistryExtractsFiles { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
}
