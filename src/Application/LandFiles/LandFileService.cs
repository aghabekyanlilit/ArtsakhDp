using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.LandFiles.Models.Commands;

namespace ArtsakhApp.Application.LandFiles;
public class LandFileService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService) : ILandFileService
{
    public async Task CreateLandFilesAsync(CreateLandFilesCommand request, CancellationToken cancellationToken)
    {
        var fileMetadataIds = request.FileMetadataIds;

        var entities = fileMetadataIds
            .Distinct()
            .Select(fileMetadataId => new LandFile
            {
                LandId = request.LandId,
                FileMetadataId = fileMetadataId
            }).ToList();

        await context.LandFiles.AddRangeAsync(entities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteLandFilesAsync(DeleteLandFilesCommand request, CancellationToken cancellationToken)
    {
        var landFiles = await context.LandFiles
            .Where(x => x.LandId == request.LandId && request.FileMetadataIds.Contains(x.FileMetadataId))
            .ToListAsync(cancellationToken);

        context.LandFiles.RemoveRange(landFiles);

        foreach (var landFile in landFiles)
        {
            await fileMetadataService.DeleteFileMetadataAsync(landFile.FileMetadataId, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
