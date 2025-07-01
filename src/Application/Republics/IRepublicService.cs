using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Republics.Models.Commands;
using ArtsakhApp.Application.Republics.Models.Queries;
using ArtsakhApp.Application.Republics.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics;
public interface IRepublicService
{
    Task<Guid> CreateAsync(CreateRepublicCommand request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateRepublicCommand request, CancellationToken cancellationToken);
    Task<RepublicResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetAllPaginatedAsync(
        GetPaginatedRepublicsQuery request,
        CancellationToken cancellationToken);
    Task<PaginatedList<RepublicResponse>> GetActivePaginatedAsync(
        GetPaginatedRepublicsQuery request,
        CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}
