using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Models.Commands;
public class CreateMovablePropertyCommand
{
    public Guid? OwnerPersonId { get; set; }
    public Guid? LegalPersonId { get; set; }
    public MovablePropertyType Type { get; set; }
    public string Brand { get; set; }
    public string BodyType { get; set; }
    public string? ReleaseDate { get; set; }
    public string? VinCode { get; set; }
    public string? RegistrationNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasTechnicalPassportFiles { get; set; }
    public List<Guid> CoOwnerIds { get; set; }
}
