using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Commands;
public class CreateLegalPersonCommand
{
    public Guid? OwnerPersonId { get; set; }
    public Guid? LegalPersonId { get; set; }
    public string Name { get; set; }
    public string? TaxNumber { get; set; }
    public OrganizationType OrganizationType { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? RegistrationDate { get; set; }
    public UpsertAddressCommand Address { get; set; }
    public decimal OwnershipPercentage { get; set; }
    public decimal? LastYearTurnover { get; set; }
    public decimal? AssetsValue { get; set; }
    public decimal? BusinessEstimatedValue { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasRegistryExtractFiles { get; set; }
    public List<CoOwnerWithPercentage> CoOwners { get; set; }
}
