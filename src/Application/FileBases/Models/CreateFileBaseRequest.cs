using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.FileBases.Models;
public class CreateFileBaseRequest
{
    public Stream Stream { set; get; }
    public string Filename { set; get; }
    public string ContentType { set; get; }
    public string Extenstion { set; get; }
    public long FileSize { set; get; }
    public FileType FileType { set; get; }
}
