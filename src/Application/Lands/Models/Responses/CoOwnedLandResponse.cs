using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;

namespace ArtsakhApp.Application.Lands.Models.Responses;
public class CoOwnedLandResponse : LandResponse
{
    public OwnerResponse Owner { get; set; }
}
