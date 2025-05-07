using ArtsakhApp.Application.BuildingFileBases.Models;

namespace ArtsakhApp.Application.BuildingFileBases;
public interface IBuildingFileBaseService
{
    Task CreateBuildingFileBasesAsync(CreateBuildingFileBasesRequest request, CancellationToken cancellationToken);
    Task DeleteBuildingFileBasesAsync(DeleteBuildingFileBasesRequest request, CancellationToken cancellationToken);
}
