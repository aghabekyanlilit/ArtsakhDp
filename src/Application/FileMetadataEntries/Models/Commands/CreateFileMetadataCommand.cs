namespace ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
public class CreateFileMetadataCommand
{
    public Stream Stream { set; get; }
    public string Filename { set; get; }
    public string ContentType { set; get; }
    public string Extenstion { set; get; }
    public long FileSize { set; get; }
}
