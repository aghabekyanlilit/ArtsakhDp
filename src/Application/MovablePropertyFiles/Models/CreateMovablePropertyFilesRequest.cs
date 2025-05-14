using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovablePropertyFiles.Models;
public class CreateMovablePropertyFilesRequest
{
    public Guid MovablePropertyId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
    public MovablePropertyFileType FileType { get; set; }
}
