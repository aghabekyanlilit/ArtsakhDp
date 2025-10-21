using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Commands;
public class CreateBuildingCommand
{
    public Guid? OwnerPersonId { get; set; }
    public Guid? LegalPersonId { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public string? CertificateNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public UpsertAddressCommand RegistrationAddress { get; set; }
    public List<Guid> CoOwnerIds { get; set; }
}
