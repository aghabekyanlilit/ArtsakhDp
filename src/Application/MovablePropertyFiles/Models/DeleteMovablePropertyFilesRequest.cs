namespace ArtsakhApp.Application.MovablePropertyFiles.Models;
public class DeleteMovablePropertyFilesRequest
{
    public Guid MovablePropertyId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}

