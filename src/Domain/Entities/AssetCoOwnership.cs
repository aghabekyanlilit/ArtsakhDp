namespace ArtsakhApp.Domain.Entities;
public class AssetCoOwnership : BaseAuditableEntity
{
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
    public Guid AssetId { get; set; }
    public AssetType AssetType { get; set; }
    public decimal? OwnershipPercentage { get; set; }
}
