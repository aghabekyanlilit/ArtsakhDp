using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Base;
public abstract class CreateBuildingRequestBase
{
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public CreateAddressRequest RegistrationAddress { get; set; }
    public string CertificateNumber { get; set; }
    public string CertificateDetails { get; set; }
}
