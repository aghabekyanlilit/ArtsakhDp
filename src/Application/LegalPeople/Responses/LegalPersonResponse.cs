using ArtsakhApp.Application.Addresses.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Responses;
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
    public List<FileMetadataResponse> RegistrationCertificatesFiles { get; set; }
    public List<FileMetadataResponse> RegistryExtractsFiles { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
}
