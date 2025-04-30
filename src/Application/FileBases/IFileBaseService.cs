using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Application.FileBases.Responses;

namespace ArtsakhApp.Application.FileBases;
public interface IFileBaseService
{
    Task<Guid> CreateFileBaseAsync(CreateFileBaseRequest request, CancellationToken cancellationToken);
    Task DeleteFileBaseAsync(Guid id, CancellationToken cancellationToken);
    Task<DownloadFileResponse> DownloadFileBaseAsync(Guid id, CancellationToken cancellationToken);
}
