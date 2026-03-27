namespace ArtsakhApp.Domain.Entities;

public class NewsAdditionalImage : BaseAuditableEntity
{
    public Guid NewsVersionId { get; set; }
    public NewsVersion NewsVersion { get; set; } = default!;
    public Guid FileMetadataId { get; set; }
    public FileMetadata FileMetadata { get; set; } = default!;
}
