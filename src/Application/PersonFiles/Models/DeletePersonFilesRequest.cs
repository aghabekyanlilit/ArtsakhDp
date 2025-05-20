namespace ArtsakhApp.Application.PersonFiles.Models;
public class DeletePersonFilesRequest
{
    public Guid PersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}

