namespace ArtsakhApp.Domain.Entities;
public class LegalPersonFile : BaseAuditableEntity
{
    public Guid LegalPersonId { get; set; }
    public LegalPerson LegalPerson { get; set; }

    public Guid FileMetadataId { get; set; }
    public FileMetadata FileMetadata { get; set; }

    public LegalPersonFileType FileType { get; set; }
}
