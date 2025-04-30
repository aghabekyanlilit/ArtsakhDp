namespace ArtsakhApp.Domain.Entities;
public class FileBase : BaseAuditableEntity
{
    public string Filename { set; get; }
    public string Path { set; get; }
    public string ContentType { set; get; }
    public string Extenstion { set; get; }
    public long FileSize { set; get; }
    public FileType FileType { set; get; }
}
