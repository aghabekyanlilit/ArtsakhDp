using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Responses.Base;

namespace ArtsakhApp.Application.MovableProperties.Models.Responses;

public class MovablePropertyDetailResponse : MovablePropertyBaseResponse
{
    public OwnerResponse Owner { get; set; }
    public List<CoOwnerDetailResponse> CoOwners { get; set; }
}
