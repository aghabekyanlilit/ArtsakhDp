using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Republics.Models;
using ArtsakhApp.Application.Republics.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics;
public interface IRepublicService
{
    Task<Guid> CreateAsync(CreateRepublicRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateRepublicRequest request, CancellationToken cancellationToken);
    Task<RepublicResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetAllPaginatedAsync(
        GetPaginatedRepublicsQuery request,
        CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetActivePaginatedAsync(
        GetPaginatedRepublicsQuery request,
        CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}
