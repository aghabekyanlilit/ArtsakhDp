using ArtsakhApp.Application.MovablePropertyFiles.Models;

namespace ArtsakhApp.Application.MovablePropertyFiles;
public interface IMovablePropertyFileService
{
    Task CreateMovablePropertyFilesAsync(CreateMovablePropertyFilesRequest request, CancellationToken cancellationToken);
    Task DeleteMovablePropertyFilesAsync(DeleteMovablePropertyFilesRequest request, CancellationToken cancellationToken);
}

