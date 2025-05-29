namespace ArtsakhApp.Application.FileMetadataEntries.Responses;
public class FileMetadataResponse
{
    public Guid Id { set; get; }
    public string Filename { set; get; }
    public string Path { set; get; }
    public string Extenstion { set; get; }
    public long FileSize { set; get; }
    public string CopyPath { set; get; }
}
