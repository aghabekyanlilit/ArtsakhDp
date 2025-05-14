using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships.Models;
public class CreateAssetCoOwnershipWithPercentageRequest
{
    public Guid AssetId { get; set; }
    public AssetType AssetType { get; set; }
    public List<CoOwnerWithPercentage> CoOwners { get; set; }
}
