using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Responses.Base;

namespace ArtsakhApp.Application.Lands.Models.Responses;

public class LandDetailResponse : LandBaseResponse
{
    public OwnerResponse Owner { get; set; }
    public List<CoOwnerDetailResponse> CoOwners { get; set; }
}
