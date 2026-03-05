using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
public class CreateAssetCoOwnershipCommand
{
    public Guid AssetId { get; set; }
    public AssetType AssetType { get; set; }
    public List<Guid> CoOwnerIds { get; set; }
    public Guid AssetOwnerPersonId { get; set; }
}
