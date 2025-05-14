namespace ArtsakhApp.Application.LegalPersonFiles.Models;
public class DeleteLegalPersonFilesRequest
{
    public Guid LegalPersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}


