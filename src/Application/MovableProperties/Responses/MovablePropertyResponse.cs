using ArtsakhApp.Application.AssetCoOwnerships.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Responses;
public class MovablePropertyResponse
{
    public Guid Id { get; set; }
    public MovablePropertyType Type { get; set; }
    public string Brand { get; set; }
    public string BodyType { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public string VinCode { get; set; }
    public string RegistrationNumber { get; set; }
    public List<FileMetadataResponse> TechnicalPassportFiles { get; set; }
    public List<FileMetadataResponse> OwnershipDocumentFiles { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
}
