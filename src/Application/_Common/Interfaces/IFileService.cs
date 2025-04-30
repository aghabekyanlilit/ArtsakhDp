using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application._Common.Interfaces;
public interface IFileService
{
    Task<string> Upload(UploadFile request);
    Task<MemoryStream> Download(string path);
    Task DeleteFileAsync(string path);
}
