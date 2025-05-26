using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Provinces.Models;
using ArtsakhApp.Application.Provinces.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Provinces;
public interface IProvinceService
{
    Task<Guid> CreateAsync(CreateProvinceRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateProvinceRequest request, CancellationToken cancellationToken);
    Task<ProvinceResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<ProvinceResponse>> GetAllPaginatedAsync(GetPaginatedProvincesQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<ProvinceResponse>> GetActivePaginatedAsync(GetPaginatedProvincesQuery query, CancellationToken cancellationToken);
    Task<List<ProvinceResponse>> GetByRepublicIdAsync(GetProvincesByRepublicIdQuery query, CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}

