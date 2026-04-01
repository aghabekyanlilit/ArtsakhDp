using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PersonMerge.Models.Commands;
using ArtsakhApp.Application.PersonMerge.Models.Queries;
using ArtsakhApp.Application.PersonMerge.Models.Responses;

namespace ArtsakhApp.Application.PersonMerge;
public interface IPersonMergeService
{
    Task<Guid> MergePeopleAsync(MergePeopleCommand request, bool isSelfMerge = false, CancellationToken cancellationToken = default);
    Task<Guid> SelfMergeAsync(string socialCard, Guid? personId, CancellationToken cancellationToken);
    Task<PaginatedList<PersonMergeHistoryResponse>> GetPaginatedAsync(
        GetPersonMergeHistoriesQuery query, 
        CancellationToken cancellationToken);
}
