using ArtsakhApp.Application.Addresses.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Responses;
public class BuildingResponse
{
    public Guid Id { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public AddressResponse? Address { get; set; }
    public string CertificateNumber { get; set; }
    public string CertificateDetails { get; set; }
    public List<FileMetadataResponse> Files { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
}
