using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.PersonFileBases.Models;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonFileBases;
public class PersonFileBaseService(
    IApplicationDbContext context) : IPersonFileBaseService
{
    public async Task CreatePersonFileBasesAsync(CreatePersonFileBasesRequest request, CancellationToken cancellationToken)
    {
        var fileBaseIds = request.FileBaseIds;

        var entities = fileBaseIds
            .Distinct()
            .Select(fileBaseId => new PersonFileBase
            {
                PersonId = request.PersonId,
                FileBaseId = fileBaseId
            }).ToList();

        await context.PersonFileBases.AddRangeAsync(entities, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
