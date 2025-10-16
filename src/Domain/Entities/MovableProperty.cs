using ArtsakhApp.Domain._Common.Interfaces;

namespace ArtsakhApp.Domain.Entities;
public class MovableProperty : BaseAuditableEntity, IVerifiableEntity
{
    public string Code { get; set; }
    public MovablePropertyType Type { get; set; }
    public string Brand { get; set; }
    public string BodyType { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public string? VinCode { get; set; }
    public string? RegistrationNumber { get; set; }
    public Guid? PersonId { get; set; }
    public Person Person { get; set; }
    public Guid? LegalPersonId { get; set; }
    public LegalPerson LegalPerson { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasTechnicalPassportFiles { get; set; }
    public ICollection<MovablePropertyFile> MovablePropertyFiles { get; set; }
}

