using ArtsakhApp.Domain._Common.Interfaces;

namespace ArtsakhApp.Domain.Entities;
public class Building : BaseAuditableEntity, IVerifiableEntity
{
    public string Code { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }

    public Guid RegistrationAddressId { get; set; }
    public Address RegistrationAddress { get; set; }

    public string? CertificateNumber { get; set; }
    public Guid? PersonId { get; set; }
    public Person Person { get; set; }
    public Guid? LegalPersonId { get; set; }
    public LegalPerson LegalPerson { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public bool HasCertificateFiles { get; set; }
    public ICollection<BuildingFile> BuildingFiles { get; set; }
}
