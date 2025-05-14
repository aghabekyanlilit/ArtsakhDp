namespace ArtsakhApp.Application.BuildingFiles.Models;
public class DeleteBuildingFilesRequest
{
    public Guid BuildingId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}
