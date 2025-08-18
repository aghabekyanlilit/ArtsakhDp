using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;

namespace ArtsakhApp.Application.Buildings.Models.Responses;
public class CoOwnedBuildingResponse : BuildingResponse
{
    public OwnerResponse Owner { get; set; } 
}

