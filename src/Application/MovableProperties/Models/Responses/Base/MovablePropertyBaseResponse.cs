using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Models.Responses.Base;
public class MovablePropertyBaseResponse
{
    public Guid Id { get; set; }
    public MovablePropertyType Type { get; set; }
    public string Brand { get; set; }
    public string BodyType { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public string? VinCode { get; set; }
    public string? RegistrationNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasTechnicalPassportFiles { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public string? OwnerFullName { get; set; }
    public string? OwnerSocialCard { get; set; }
    public string Code { get; set; }
}
