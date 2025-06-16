using ArtsakhApp.Application.BuildingFiles.Models.Commands;

namespace ArtsakhApp.Application.BuildingFiles;
public interface IBuildingFileService
{
    Task CreateBuildingFilesAsync(CreateBuildingFilesCommand request, CancellationToken cancellationToken);
    Task DeleteBuildingFilesAsync(DeleteBuildingFilesCommand request, CancellationToken cancellationToken);
}
