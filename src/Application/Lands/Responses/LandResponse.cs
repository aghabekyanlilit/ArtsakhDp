using ArtsakhApp.Application.Addresses.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Responses;
public class LandResponse
{
    public Guid Id { get; set; }
    public LandType LandType { get; set; }
    public decimal Area { get; set; }
    public AddressResponse? Address { get; set; }
    public List<FileMetadataResponse> Files { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
}
