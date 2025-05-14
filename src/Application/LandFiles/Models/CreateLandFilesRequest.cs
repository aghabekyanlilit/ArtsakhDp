namespace ArtsakhApp.Application.LandFiles.Models;
public class CreateLandFilesRequest
{
    public Guid LandId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}
