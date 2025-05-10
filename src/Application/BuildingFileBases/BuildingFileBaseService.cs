using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.BuildingFileBases.Models;
using ArtsakhApp.Application.FileBases;

namespace ArtsakhApp.Application.BuildingFileBases;
public class BuildingFileBaseService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService) : IBuildingFileBaseService
{
    public async Task CreateBuildingFileBasesAsync(CreateBuildingFileBasesRequest request, CancellationToken cancellationToken)
    {
        var fileBaseIds = request.FileBaseIds; 
     
        var entities = fileBaseIds
            .Distinct()
            .Select(fileBaseId => new BuildingFileBase
            {
                BuildingId = request.BuildingId,
                FileBaseId = fileBaseId
            }).ToList();

        await context.BuildingFileBases.AddRangeAsync(entities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteBuildingFileBasesAsync(DeleteBuildingFileBasesRequest request, CancellationToken cancellationToken)
    {
        var existingFileBases = await context.BuildingFileBases
            .Where(x => x.BuildingId == request.BuildingId && request.FileBaseIds.Contains(x.FileBaseId))
            .ToListAsync(cancellationToken);

        context.BuildingFileBases.RemoveRange(existingFileBases);

        foreach (var fileBase in existingFileBases)
        {
            await fileMetadataService.DeleteFileBaseAsync(fileBase.FileBaseId, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
