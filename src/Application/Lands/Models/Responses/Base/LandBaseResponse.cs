using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Responses.Base;
public class LandBaseResponse
{
    public Guid Id { get; set; }
    public LandType LandType { get; set; }
    public decimal Area { get; set; }
    public string? CertificateNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public AddressResponse? Address { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public string? OwnerFullName { get; set; }
    public string? OwnerSocialCard { get; set; }
    public string Code { get; set; }    
}
