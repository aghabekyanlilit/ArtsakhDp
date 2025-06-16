using ArtsakhApp.Application.FileStorages.Models.Commands;

namespace ArtsakhApp.Application._Common.Interfaces;
public interface IFileStorageService
{
    Task<string> Upload(UploadFileCommand request);
    Task<MemoryStream> Download(string path);
    Task DeleteFileAsync(string path);
}
