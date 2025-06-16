using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.MovablePropertyFiles.Models.Commands;

namespace ArtsakhApp.Application.MovablePropertyFiles;
public class MovablePropertyFileService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService) : IMovablePropertyFileService
{
    public async Task CreateMovablePropertyFilesAsync(CreateMovablePropertyFilesCommand request, CancellationToken cancellationToken)
    {
        var fileMetadataIds = request.FileMetadataIds;

        var entities = fileMetadataIds
            .Distinct()
            .Select(fileMetadataId => new MovablePropertyFile
            {
                MovablePropertyId = request.MovablePropertyId,
                FileMetadataId = fileMetadataId,
                FileType = request.FileType
            }).ToList();

        await context.MovablePropertyFiles.AddRangeAsync(entities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteMovablePropertyFilesAsync(DeleteMovablePropertyFilesCommand request, CancellationToken cancellationToken)
    {
        var existingFiles = await context.MovablePropertyFiles
            .Where(x => x.MovablePropertyId == request.MovablePropertyId && request.FileMetadataIds.Contains(x.FileMetadataId))
            .ToListAsync(cancellationToken);

        context.MovablePropertyFiles.RemoveRange(existingFiles);

        foreach (var file in existingFiles)
        {
            await fileMetadataService.DeleteFileMetadataAsync(file.FileMetadataId, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
