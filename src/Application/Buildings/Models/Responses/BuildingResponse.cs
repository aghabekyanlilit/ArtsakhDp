using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Responses.Base;

namespace ArtsakhApp.Application.Buildings.Models.Responses;
public class BuildingResponse : BuildingBaseResponse
{
    //public List<FileMetadataResponse> Files { get; set; }
    public List<CoOwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
