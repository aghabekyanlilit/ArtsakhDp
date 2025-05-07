namespace ArtsakhApp.Application.BuildingFileBases.Models;
public class CreateBuildingFileBasesRequest
{
    public Guid BuildingId { get; set; }
    public List<Guid> FileBaseIds { get; set; }
}
