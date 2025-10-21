using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Commands;
public class CreateLandCommand 
{
    public Guid? OwnerPersonId { get; set; }
    public Guid? LegalPersonId { get; set; }
    public LandType LandType { get; set; }
    public decimal Area { get; set; }
    public string? CertificateNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public UpsertAddressCommand Address { get; set; }
    public List<Guid> CoOwnerIds { get; set; }
}
