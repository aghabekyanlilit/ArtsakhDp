using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonMergeHistories;
public class PersonMergeHistoryService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : IPersonMergeHistoryService
{
    public async Task CreateAsync(
       Guid mergedPersonId,
       Guid retainedPersonId,
       CancellationToken cancellationToken)
    {
        var history = new PersonMergeHistory
        {
            Id = Guid.NewGuid(),
            MergedPersonId = mergedPersonId,
            RetainedPersonId = retainedPersonId,
            MergedAt = DateTime.UtcNow,
            MergedByUserId = currentUserService.Id!
        };
       
       // await context.PersonMergeHistories.AddAsync(history, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
