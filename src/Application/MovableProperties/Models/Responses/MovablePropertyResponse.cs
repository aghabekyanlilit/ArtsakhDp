using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Models.Responses;
public class MovablePropertyResponse
{
    public Guid Id { get; set; }
    public MovablePropertyType Type { get; set; }
    public string Brand { get; set; }
    public string BodyType { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public string VinCode { get; set; }
    public string RegistrationNumber { get; set; }
    public bool HasCertificateFiles { get; set; }
    public bool HasTechnicalPassportFiles { get; set; }
    //public List<FileMetadataResponse> TechnicalPassportFiles { get; set; }
    //public List<FileMetadataResponse> OwnershipDocumentFiles { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
}
