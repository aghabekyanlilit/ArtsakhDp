using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Application.FileBases.Responses;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.FileBases;
public interface IFileBaseService
{
    //Task<Guid> CreateFileBaseAsync(CreateFileBaseRequest request, CancellationToken cancellationToken);
    //Task<Guid> CreateFileBaseAsync(IFormFile file, FileType fileType, CancellationToken cancellationToken);
    Task<List<Guid>> CreateFileBasesAsync(List<CreateFileBaseRequest> requests, FileType fileType, CancellationToken cancellationToken);
    List<CreateFileBaseRequest> PrepareFileBaseRequests(List<IFormFile> files);
    Task DeleteFileBaseAsync(Guid id, CancellationToken cancellationToken);
    Task<DownloadFileResponse> DownloadFileBaseAsync(Guid id, CancellationToken cancellationToken);
    Task<DownloadFileResponse> DownloadFileByPathAsync(string path, CancellationToken cancellationToken);
}
