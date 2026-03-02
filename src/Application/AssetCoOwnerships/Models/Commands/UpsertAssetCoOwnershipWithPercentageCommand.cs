using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
public class UpsertAssetCoOwnershipWithPercentageCommand
{
    public Guid AssetId { get; set; }
    public AssetType AssetType { get; set; }
    public List<CoOwnerWithPercentage> CoOwners { get; set; }
    public Guid AssetOwnerPersonId { get; set; }
}

public class CoOwnerWithPercentage
{
    public Guid CoOwnerId { get; set; }
    public decimal OwnershipPercentage { get; set; }
}
