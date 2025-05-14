using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.FileMetadataEntries.Responses;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.FileMetadataEntries;
public interface IFileMetadataService
{
    //Task<Guid> CreateFileBaseAsync(CreateFileBaseRequest request, CancellationToken cancellationToken);
    //Task<Guid> CreateFileBaseAsync(IFormFile file, FileType fileType, CancellationToken cancellationToken);
    Task<List<Guid>> CreateFileMetadataEntriesAsync(List<CreateFileMetadataRequest> requests, CancellationToken cancellationToken);
    List<CreateFileMetadataRequest> PrepareFileMetadataEntriesRequests(List<IFormFile> files);
    Task DeleteFileMetadataAsync(Guid id, CancellationToken cancellationToken);
    Task<DownloadFileResponse> DownloadFileMetadataAsync(Guid id, CancellationToken cancellationToken);
    Task<DownloadFileResponse> DownloadFileByPathAsync(string path, CancellationToken cancellationToken);
}
