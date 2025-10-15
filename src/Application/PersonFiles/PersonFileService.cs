using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonFiles;
public class PersonFileService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService) : IPersonFileService
{
    public async Task CreatePersonFileAsync(Guid personId, Guid fileMetadataId, PersonFileType fileType, CancellationToken cancellationToken)
    {
        var entity = new PersonFile
        {
            PersonId = personId,
            FileMetadataId = fileMetadataId,
            FileType = fileType,
        };

        await context.PersonFiles.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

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

    public async Task DeletePersonFileAsync(DeletePersonFileCommand request, CancellationToken cancellationToken)
    {
        var personId = request.PersonId ?? currentUserService.PersonId; 
        var existing = await context.PersonFiles
            .FirstOrDefaultAsync(x => x.PersonId == personId && x.FileMetadataId == request.FileMetadataId, cancellationToken);

        if (existing != null)
        {
            context.PersonFiles.Remove(existing);
            await fileMetadataService.DeleteFileMetadataAsync(existing.FileMetadataId, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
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

    public async Task<List<PersonFile>> GetPersonFilesAsync(
        Guid personId,
        CancellationToken cancellationToken)
    {
        var fileMetadataList = await context.PersonFiles
            .Where(pf => pf.PersonId == personId)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return fileMetadataList;
    }
}
