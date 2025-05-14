using ArtsakhApp.Application.LandFiles.Models;

namespace ArtsakhApp.Application.LandFiles;
public interface ILandFileService
{
    Task CreateLandFilesAsync(CreateLandFilesRequest request, CancellationToken cancellationToken);
    Task DeleteLandFilesAsync(DeleteLandFilesRequest request, CancellationToken cancellationToken);
}

