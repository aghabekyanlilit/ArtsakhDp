using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Responses.Base;
public class BuildingBaseResponse 
{
    public Guid Id { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public AddressResponse? Address { get; set; }
    public string? CertificateNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public string? OwnerFullName { get; set; }
    public string? OwnerSocialCard { get; set; }
    public string Code { get; set; }
}
