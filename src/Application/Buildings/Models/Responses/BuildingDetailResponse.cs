using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Responses.Base;

namespace ArtsakhApp.Application.Buildings.Models.Responses;

public class BuildingDetailResponse : BuildingBaseResponse
{
    public OwnerResponse Owner { get; set; }
    public List<CoOwnerDetailResponse> CoOwners { get; set; }
}
