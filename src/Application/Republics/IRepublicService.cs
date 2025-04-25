using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Republics.Models;
using ArtsakhApp.Application.Republics.Responses;

namespace ArtsakhApp.Application.Republics;
public interface IRepublicService
{
    Task<Guid> CreateAsync(CreateRepublicRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateRepublicRequest request, CancellationToken cancellationToken);
    Task<RepublicResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetAllPaginatedAsync(
        PaginatedQuery query, 
        CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetActivePaginatedAsync(
        PaginatedQuery query, 
        CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}
