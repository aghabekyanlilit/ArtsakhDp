namespace ArtsakhApp.Application.LegalPersonFiles.Models.Commands;
public class DeleteLegalPersonFilesCommand
{
    public Guid LegalPersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}


