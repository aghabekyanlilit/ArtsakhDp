using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application._Common.Interfaces;
public interface IFileStorageService
{
    Task<string> Upload(UploadFileRequest request);
    Task<MemoryStream> Download(string path);
    Task DeleteFileAsync(string path);
}
