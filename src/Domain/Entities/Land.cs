using ArtsakhApp.Domain._Common.Interfaces;

namespace ArtsakhApp.Domain.Entities;
public class Land : BaseAuditableEntity, IVerifiableEntity
{
    public string Code { get; set; }
    public LandType LandType { get; set; }
    public decimal Area { get; set; }
    public string? CertificateNumber { get; set; }

    public Guid AddressId { get; set; }
    public Address Address { get; set; }
    public Guid? PersonId { get; set; }
    public Person Person { get; set; }
    public Guid? LegalPersonId { get; set; }
    public LegalPerson LegalPerson { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public bool HasCertificateFiles { get; set; }
    public ICollection<LandFile> LandFiles { get; set; }
}
