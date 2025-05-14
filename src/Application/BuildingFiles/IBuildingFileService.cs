using ArtsakhApp.Application.BuildingFiles.Models;

namespace ArtsakhApp.Application.BuildingFiles;
public interface IBuildingFileService
{
    Task CreateBuildingFilesAsync(CreateBuildingFilesRequest request, CancellationToken cancellationToken);
    Task DeleteBuildingFilesAsync(DeleteBuildingFilesRequest request, CancellationToken cancellationToken);
}
