using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PersonMerge.Models.Commands;
using ArtsakhApp.Application.PersonMerge.Models.Queries;
using ArtsakhApp.Application.PersonMerge.Models.Responses;

namespace ArtsakhApp.Application.PersonMerge;
public interface IPersonMergeService
{
    Task<Guid> MergePeopleAsync(MergePeopleCommand request, CancellationToken cancellationToken);
    Task<Guid> SelfMergeAsync(string socialCard, CancellationToken cancellationToken);
    Task<PaginatedList<PersonMergeHistoryResponse>> GetPaginatedAsync(
        GetPersonMergeHistoriesQuery query, 
        CancellationToken cancellationToken);
}
