using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.LegalPersonFiles.Models.Commands;

namespace ArtsakhApp.Application.LegalPersonFiles;
public class LegalPersonFileService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService) : ILegalPersonFileService
{
    public async Task CreateLegalPersonFilesAsync(CreateLegalPersonFilesCommand request, CancellationToken cancellationToken)
    {
        var fileMetadataIds = request.FileMetadataIds;

        var entities = fileMetadataIds
            .Distinct()
            .Select(fileMetadataId => new LegalPersonFile
            {
                LegalPersonId = request.LegalPersonId,
                FileMetadataId = fileMetadataId,
                FileType = request.FileType,
            }).ToList();

        await context.LegalPersonFiles.AddRangeAsync(entities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteLegalPersonFilesAsync(DeleteLegalPersonFilesCommand request, CancellationToken cancellationToken)
    {
        var existingFiles = await context.LegalPersonFiles
            .Where(x => x.LegalPersonId == request.LegalPersonId && request.FileMetadataIds.Contains(x.FileMetadataId))
            .ToListAsync(cancellationToken);

        context.LegalPersonFiles.RemoveRange(existingFiles);

        foreach (var file in existingFiles)
        {
            await fileMetadataService.DeleteFileMetadataAsync(file.FileMetadataId, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
