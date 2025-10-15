using ArtsakhApp.Domain._Common.Interfaces;

namespace ArtsakhApp.Domain.Entities;
public class LegalPerson : BaseAuditableEntity, IVerifiableEntity
{
    public string Code { get; set; }
    public string Name { get; set; }
    public string? TaxNumber { get; set; }
    public OrganizationType OrganizationType { get; set; }
    public string? RegistrationNumber { get; set; }
    public DateTime? RegistrationDate { get; set; }
    public Guid AddressId { get; set; }
    public Address Address { get; set; }
    public decimal OwnershipPercentage { get; set; }
    public decimal? LastYearTurnover { get; set; }
    public decimal? AssetsValue { get; set; }
    public decimal? BusinessEstimatedValue { get; set; }
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasRegistryExtractFiles { get; set; }
    public ICollection<LegalPersonFile> LegalPersonFiles { get; set; }
}

