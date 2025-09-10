using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.People.Models.Commands.Merge;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.People;
public partial class PersonService : IPersonService
{
    public async Task<Guid> MergePeopleAsync(MergePeopleCommand request, CancellationToken cancellationToken)
    { 
        var personA = await context.People
            .Include(p => p.PersonTranslations)
            .Include(p => p.AssetCoOwnerships)
            .Include(p => p.RelationshipsFrom)
            .Include(p => p.RelationshipsTo)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == request.FirstPersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.FirstPersonId);

        var personB = await context.People
            .Include(p => p.PersonTranslations)
            .Include(p => p.AssetCoOwnerships)
            .Include(p => p.RelationshipsFrom)
            .Include(p => p.RelationshipsTo)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == request.SecondPersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.SecondPersonId);

        var retainedPerson = ChooseRetainedPerson(personA, personB);
        var mergedPerson = retainedPerson == personA ? personB : personA;

        mergedPerson.PersonFiles = await context.PersonFiles
            .Where(f => f.PersonId == mergedPerson.Id)
            .ToListAsync(cancellationToken);

        retainedPerson.PersonFiles ??= new List<PersonFile>();
        foreach (var file in mergedPerson.PersonFiles)
        {
            file.PersonId = retainedPerson.Id;
            retainedPerson.PersonFiles.Add(file);
        }

        retainedPerson.AssetCoOwnerships ??= new List<AssetCoOwnership>();
        foreach (var co in mergedPerson.AssetCoOwnerships)
        {
            co.PersonId = retainedPerson.Id;
            retainedPerson.AssetCoOwnerships.Add(co);
        }

        mergedPerson.RelationshipsFrom ??= new List<PersonRelationship>();
        foreach (var rel in mergedPerson.RelationshipsFrom)
        {
            rel.FromPersonId = retainedPerson.Id;
            retainedPerson.RelationshipsFrom.Add(rel);
        }

        mergedPerson.RelationshipsTo ??= new List<PersonRelationship>();
        foreach (var rel in mergedPerson.RelationshipsTo)
        {
            rel.ToPersonId = retainedPerson.Id;
            retainedPerson.RelationshipsTo.Add(rel);
        }

        foreach (var t in mergedPerson.PersonTranslations)
        {
            if (!retainedPerson.PersonTranslations.Any(rt => rt.Language == t.Language))
                retainedPerson.PersonTranslations.Add(t);
        }

        //mergedPerson.MergedToPersonId = retainedPerson.Id;

        await personMergeHistoryService.CreateAsync(mergedPerson.Id, retainedPerson.Id, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return retainedPerson.Id;
    }

    private static Person ChooseRetainedPerson(Person a, Person b)
    {
        // User > FamilyMember > CoOwner > plain Person
        if (a.User != null) return a;
        if (b.User != null) return b;

        if (a.RelationshipsFrom.Any() || a.RelationshipsTo.Any()) return a;
        if (b.RelationshipsFrom.Any() || b.RelationshipsTo.Any()) return b;

        if (a.AssetCoOwnerships.Any()) return a;
        if (b.AssetCoOwnerships.Any()) return b;

        return a;
    }
}
