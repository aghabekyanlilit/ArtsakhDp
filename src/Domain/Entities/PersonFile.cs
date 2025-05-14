namespace ArtsakhApp.Domain.Entities;
public class PersonFile : BaseAuditableEntity
{
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
    public Guid FileMetadataId { get; set; }
    public FileMetadata FileMetadata { get; set; }
    public PersonFileType FileType { get; set; }    
}
