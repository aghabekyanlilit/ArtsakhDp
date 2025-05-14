namespace ArtsakhApp.Application.FileMetadataEntries.Responses;
public class DownloadFileResponse(string filename, string path, string contentType)
{
    public string Filename { set; get; } = filename;
    public string Path { set; get; } = path;
    public string ContentType { set; get; } = contentType;
}
