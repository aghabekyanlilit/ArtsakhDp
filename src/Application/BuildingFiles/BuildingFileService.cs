using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.BuildingFiles.Models.Commands;

namespace ArtsakhApp.Application.BuildingFiles;
public class BuildingFileService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService) : IBuildingFileService
{
    public async Task CreateBuildingFilesAsync(CreateBuildingFilesCommand request, CancellationToken cancellationToken)
    {
        var fileMetadataIds = request.FileMetadataIds; 
     
        var entities = fileMetadataIds
            .Distinct()
            .Select(fileMetadataId => new BuildingFile
            {
                BuildingId = request.BuildingId,
                FileMetadataId = fileMetadataId
            }).ToList();

        await context.BuildingFiles.AddRangeAsync(entities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteBuildingFilesAsync(DeleteBuildingFilesCommand request, CancellationToken cancellationToken)
    {
        var existingFiles = await context.BuildingFiles
            .Where(x => x.BuildingId == request.BuildingId && request.FileMetadataIds.Contains(x.FileMetadataId))
            .ToListAsync(cancellationToken);

        context.BuildingFiles.RemoveRange(existingFiles);

        foreach (var file in existingFiles)
        {
            await fileMetadataService.DeleteFileMetadataAsync(file.FileMetadataId, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
