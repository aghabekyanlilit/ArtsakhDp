namespace ArtsakhApp.Application.LandFiles.Models.Commands;
public class DeleteLandFilesCommand
{
    public Guid LandId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}

