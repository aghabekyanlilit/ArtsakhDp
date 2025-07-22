using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Responses;
public class LandResponse
{
    public Guid Id { get; set; }
    public LandType LandType { get; set; }
    public decimal Area { get; set; }
    public string CertificateNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public AddressResponse? Address { get; set; }
    //public List<FileMetadataResponse> Files { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
}
