namespace ArtsakhApp.Domain.Entities;

public class NewsAdditionalImage : BaseAuditableEntity
{
    public Guid NewsItemId { get; set; }
    public NewsItem NewsItem { get; set; }
    public Guid FileMetadataId { get; set; }
    public FileMetadata FileMetadata { get; set; }
}
