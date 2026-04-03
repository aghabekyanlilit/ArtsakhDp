namespace ArtsakhApp.Domain.Entities;
public class FileMetadata : BaseAuditableEntity
{
    public string Filename { set; get; }
    public string Path { set; get; }
    public string ContentType { set; get; }
    public string Extenstion { set; get; }
    public long FileSize { set; get; }
    public FileStatus Status { set; get; } = FileStatus.Temporary;
}
