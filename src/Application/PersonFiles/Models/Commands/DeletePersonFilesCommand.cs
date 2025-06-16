namespace ArtsakhApp.Application.PersonFiles.Models.Commands;
public class DeletePersonFilesCommand
{
    public Guid PersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}

