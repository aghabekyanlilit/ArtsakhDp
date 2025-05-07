using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships.Models;
public class CreateAssetCoOwnershipRequest
{
    public Guid AssetId { get; set; }
    public AssetType AssetType { get; set; }
    public List<Guid> CoOwnerIds { get; set; }
    public decimal? OwnershipPercentage { get; set; }
}
