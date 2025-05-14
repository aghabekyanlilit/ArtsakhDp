using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.PersonFiles.Models;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonFiles;
public class PersonFileService(
    IApplicationDbContext context) : IPersonFileService
{
    public async Task CreatePersonFilesAsync(CreatePersonFilesRequest request, CancellationToken cancellationToken)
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
}
