using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.FileMetadataEntries;
public interface IFileMetadataService
{
    List<CreateFileMetadataCommand> PrepareFileMetadataEntriesRequests(List<IFormFile> files);

    Task<List<Guid>> CreateFileMetadataEntriesAsync(List<CreateFileMetadataCommand> requests, CancellationToken cancellationToken);
    Task<Guid> CreateFileMetadataEntryAsync(CreateFileMetadataCommand request, CancellationToken cancellationToken);

    Task DeleteFileMetadataAsync(Guid id, CancellationToken cancellationToken);
    Task ConfirmFileMetadataEntriesAsync(List<Guid> ids, CancellationToken cancellationToken);
    Task ConfirmFileMetadataEntryAsync(Guid id, CancellationToken cancellationToken);
    Task<DownloadFileResponse> DownloadFileMetadataAsync(Guid id, CancellationToken cancellationToken);
    Task<DownloadFileResponse> DownloadFileByPathAsync(string path, CancellationToken cancellationToken);
}
