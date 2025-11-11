using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Responses.Base;

namespace ArtsakhApp.Application.Buildings.Models.Responses;
public class UserBuildingResponse : BuildingBaseResponse
{
    public List<OwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
