namespace ArtsakhApp.Application.LandFiles.Models;
public class DeleteLandFilesRequest
{
    public Guid LandId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}

