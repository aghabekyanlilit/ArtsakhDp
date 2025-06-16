using ArtsakhApp.Application.LandFiles.Models.Commands;

namespace ArtsakhApp.Application.LandFiles;
public interface ILandFileService
{
    Task CreateLandFilesAsync(CreateLandFilesCommand request, CancellationToken cancellationToken);
    Task DeleteLandFilesAsync(DeleteLandFilesCommand request, CancellationToken cancellationToken);
}

