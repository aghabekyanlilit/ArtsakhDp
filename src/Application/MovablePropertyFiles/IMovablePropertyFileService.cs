using ArtsakhApp.Application.MovablePropertyFiles.Models.Commands;

namespace ArtsakhApp.Application.MovablePropertyFiles;
public interface IMovablePropertyFileService
{
    Task CreateMovablePropertyFilesAsync(CreateMovablePropertyFilesCommand request, CancellationToken cancellationToken);
    Task DeleteMovablePropertyFilesAsync(DeleteMovablePropertyFilesCommand request, CancellationToken cancellationToken);
}

