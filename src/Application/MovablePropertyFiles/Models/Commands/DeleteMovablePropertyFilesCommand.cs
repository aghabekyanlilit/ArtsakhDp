namespace ArtsakhApp.Application.MovablePropertyFiles.Models.Commands;
public class DeleteMovablePropertyFilesCommand
{
    public Guid MovablePropertyId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}

