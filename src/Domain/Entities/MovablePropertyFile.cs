namespace ArtsakhApp.Domain.Entities;
public class MovablePropertyFile : BaseAuditableEntity
{
    public Guid MovablePropertyId { get; set; }
    public MovableProperty MovableProperty { get; set; }
    public Guid FileMetadataId { get; set; }
    public FileMetadata FileMetadata { get; set; }
    public MovablePropertyFileType FileType { get; set; }
}
