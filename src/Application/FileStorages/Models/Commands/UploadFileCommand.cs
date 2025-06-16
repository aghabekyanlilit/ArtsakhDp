namespace ArtsakhApp.Application.FileStorages.Models.Commands;
public class UploadFileCommand
{
    public Stream Stream { set; get; }
    public string Filename { set; get; }
}

