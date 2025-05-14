namespace ArtsakhApp.Domain.Entities;
public class BuildingFile : BaseAuditableEntity
{
    public Guid BuildingId { get; set; }
    public Building Building { get; set; }
    public Guid FileMetadataId { get; set; }
    public FileMetadata FileMetadata { get; set; }
}
