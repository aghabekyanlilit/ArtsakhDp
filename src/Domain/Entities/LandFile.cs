namespace ArtsakhApp.Domain.Entities;
public class LandFile : BaseAuditableEntity
{
    public Guid LandId { get; set; }
    public Land Land { get; set; }
    public Guid FileMetadataId { get; set; }
    public FileMetadata FileMetadata { get; set; }
}
