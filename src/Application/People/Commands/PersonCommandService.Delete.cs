using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Commands;
public partial class PersonCommandService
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
            person.RelationshipsFrom.Count != 0 ||
            person.RelationshipsTo.Count != 0 ||
            person.AssetCoOwnerships.Count != 0;

        if (!hasOtherRelations)
        {
            var socialCard = person.SocialCard;

            context.People.Remove(person);
            await context.SaveChangesAsync(cancellationToken);

            await actionHistoryService.CreateAsync(
                   entityId: personId,
                   entityType: EntityType.Person,
                   eventType: HistoryEventType.Deleted,
                   targetDisplayName: socialCard,
                   cancellationToken: cancellationToken
            );
        }
    }
}
