namespace ArtsakhApp.Application.BuildingFiles.Models.Commands;
public class CreateBuildingFilesCommand
{
    public Guid BuildingId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}
