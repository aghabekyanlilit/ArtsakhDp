namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public async Task DeleteIfOrphanAsync(Guid personId, CancellationToken cancellationToken)
    {
        var person = await context.People
            .Include(p => p.RelationshipsTo)
            .Include(p => p.AssetCoOwnerships)
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken);

        if (person == null)
            return;

        var hasOtherRelations =
            (person.User != null) ||
            person.RelationshipsTo.Count != 0 ||
            person.AssetCoOwnerships.Count != 0;

        if (!hasOtherRelations)
        {
            context.People.Remove(person);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
