namespace ArtsakhApp.Application.PersonMergeHistories;
public interface IPersonMergeHistoryService
{
    Task CreateAsync(Guid mergedPersonId, Guid retainedPersonId, CancellationToken cancellationToken);
}
