using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships.Models;
public class DeleteAssetCoOwnershipRequest
{
    public Guid AssetId { get; set; }
    public AssetType AssetType { get; set; }
    public List<Guid> CoOwnerIds { get; set; }
}
