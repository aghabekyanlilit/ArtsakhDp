namespace ArtsakhApp.Application.BuildingFileBases.Models;
public class DeleteBuildingFileBasesRequest
{
    public Guid BuildingId { get; set; }
    public List<Guid> FileBaseIds { get; set; }
}
