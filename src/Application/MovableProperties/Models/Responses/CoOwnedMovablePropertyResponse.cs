using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;

namespace ArtsakhApp.Application.MovableProperties.Models.Responses;
public class CoOwnedMovablePropertyResponse : MovablePropertyResponse
{
    public OwnerResponse Owner { get; set; }
}
