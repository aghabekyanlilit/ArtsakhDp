using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.PeopleFileBases.Models;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PeopleFileBases;
public class PersonFileBaseService(
    IApplicationDbContext context) : IPersonFileBaseService
{
    public async Task CreatePersonFileBaseAsync(CreatePersonFileBaseRequest request, CancellationToken cancellationToken)
    {
        var peopleFileBase = new PersonFileBase
        {
            PersonId = request.PersonId,
            FileBaseId = request.FileBaseId
        };

        await context.PersonFileBases.AddAsync(peopleFileBase, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
