using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Responses.Base;

namespace ArtsakhApp.Application.MovableProperties.Models.Responses;
public class UserMovablePropertyResponse : MovablePropertyBaseResponse
{
    public List<OwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
