using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Commands.Base;
public abstract class UpdateBuildingCommandBase
{
    public Guid Id { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public UpsertAddressCommand RegistrationAddress { get; set; }
    public string CertificateNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public List<Guid> CoOwnerIds { get; set; }
}
