using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Responses.Base;

namespace ArtsakhApp.Application.Lands.Models.Responses;
public class LandResponse : LandBaseResponse
{
    //public List<FileMetadataResponse> Files { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
