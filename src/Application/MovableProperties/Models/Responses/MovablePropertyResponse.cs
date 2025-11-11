using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Responses.Base;

namespace ArtsakhApp.Application.MovableProperties.Models.Responses;
public class MovablePropertyResponse : MovablePropertyBaseResponse
{
    //public List<FileMetadataResponse> TechnicalPassportFiles { get; set; }
    //public List<FileMetadataResponse> OwnershipDocumentFiles { get; set; }
    public OwnerResponse Owner { get; set; }
    public List<OwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
