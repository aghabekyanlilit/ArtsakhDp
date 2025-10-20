using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PersonMergeHistories.Models.Queries;
using ArtsakhApp.Application.PersonMergeHistories.Models.Responses;

namespace ArtsakhApp.Application.PersonMergeHistories;
public interface IPersonMergeHistoryService
{
    Task CreateAsync(Guid mergedPersonId, Guid retainedPersonId, CancellationToken cancellationToken);

    Task<PaginatedList<PersonMergeHistoryResponse>> GetPaginatedAsync(GetPersonMergeHistoriesQuery query, CancellationToken cancellationToken);
}
