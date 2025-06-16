namespace ArtsakhApp.Domain.Entities;
public class Building : BaseAuditableEntity
{
    public BuildingType BuildingType { get; set; }

    public decimal Area { get; set; }

    public Guid RegistrationAddressId { get; set; }
    public Address RegistrationAddress { get; set; }

    public string CertificateNumber { get; set; }
    public string CertificateDetails { get; set; }
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public ICollection<BuildingFile> BuildingFiles { get; set; }
}
