using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Provinces.Models;
using ArtsakhApp.Application.Provinces.Responses;

namespace ArtsakhApp.Application.Provinces;
public interface IProvinceService
{
    Task<Guid> CreateAsync(CreateProvinceRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateProvinceRequest request, CancellationToken cancellationToken);
    Task<ProvinceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<ProvinceResponse>> GetAllPaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<ProvinceResponse>> GetActivePaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken);
    Task<List<ProvinceResponse>> GetByRepublicIdAsync(Guid republicId, CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}

