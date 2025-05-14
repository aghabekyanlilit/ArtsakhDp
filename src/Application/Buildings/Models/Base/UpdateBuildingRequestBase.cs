using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Base;
public abstract class UpdateBuildingRequestBase
{
    public Guid Id { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public UpdateAddressRequest RegistrationAddress { get; set; }
    public string CertificateNumber { get; set; }
    public string CertificateDetails { get; set; }
}
