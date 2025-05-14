namespace ArtsakhApp.Application.BuildingFiles.Models;
public class CreateBuildingFilesRequest
{
    public Guid BuildingId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}
