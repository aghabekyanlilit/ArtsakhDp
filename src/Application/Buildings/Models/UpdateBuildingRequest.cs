using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models;
public class UpdateBuildingRequest
{
    public Guid Id { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public UpdateAddressRequest RegistrationAddress { get; set; }
    public string CertificateNumber { get; set; }
    public string CertificateDetails { get; set; }
    public string CoOwnerIds { get; set; }
    public string DeletedFileBaseIds { get; set; }
}
