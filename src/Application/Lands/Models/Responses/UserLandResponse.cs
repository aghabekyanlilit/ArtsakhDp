using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Responses.Base;

namespace ArtsakhApp.Application.Lands.Models.Responses;
public class UserLandResponse : LandBaseResponse
{
    public List<OwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
