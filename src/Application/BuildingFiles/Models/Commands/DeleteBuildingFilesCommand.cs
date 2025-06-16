namespace ArtsakhApp.Application.BuildingFiles.Models.Commands;
public class DeleteBuildingFilesCommand
{
    public Guid BuildingId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
}
