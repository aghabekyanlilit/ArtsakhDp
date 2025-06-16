using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovablePropertyFiles.Models.Commands;
public class CreateMovablePropertyFilesCommand
{
    public Guid MovablePropertyId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
    public MovablePropertyFileType FileType { get; set; }
}
