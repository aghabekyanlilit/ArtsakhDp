using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Republics.Models.Commands;
using ArtsakhApp.Application.Republics.Models.Queries;
using ArtsakhApp.Application.Republics.Models.Responses;

namespace ArtsakhApp.Application.Republics;
public interface IRepublicService
{
    Task<Guid> CreateAsync(CreateRepublicCommand request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateRepublicCommand request, CancellationToken cancellationToken);
    Task<RepublicDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetAllPaginatedAsync(
        GetPaginatedRepublicsQuery request,
        CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetActivePaginatedAsync(
        GetPaginatedRepublicsQuery request,
        CancellationToken cancellationToken);
    Task ChangeStatusAsync(Guid id, CancellationToken cancellationToken);
}
