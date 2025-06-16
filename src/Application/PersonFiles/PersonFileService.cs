using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonFiles;
public class PersonFileService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService) : IPersonFileService
{
    public async Task CreatePersonFilesAsync(CreatePersonFilesCommand request, CancellationToken cancellationToken)
    {
        var fileMetadataIds = request.FileMetadataIds;

        var entities = fileMetadataIds
            .Distinct()
            .Select(fileMetadataId => new PersonFile
            {
                PersonId = request.PersonId,
                FileMetadataId = fileMetadataId,
                FileType = request.FileType,
            }).ToList();

        await context.PersonFiles.AddRangeAsync(entities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeletePersonFilesAsync(DeletePersonFilesCommand request, CancellationToken cancellationToken)
    {
        var existingFiles = await context.PersonFiles
            .Where(x => x.PersonId == request.PersonId && request.FileMetadataIds.Contains(x.FileMetadataId))
            .ToListAsync(cancellationToken);

        context.PersonFiles.RemoveRange(existingFiles);

        foreach (var file in existingFiles)
        {
            await fileMetadataService.DeleteFileMetadataAsync(file.FileMetadataId, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
