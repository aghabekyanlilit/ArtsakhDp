using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Provinces.Models.Commands;
using ArtsakhApp.Application.Provinces.Models.Queries;
using ArtsakhApp.Application.Provinces.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Provinces;
public interface IProvinceService
{
    Task<Guid> CreateAsync(CreateProvinceCommand request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateProvinceCommand request, CancellationToken cancellationToken);
    Task<ProvinceDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<ProvinceResponse>> GetAllPaginatedAsync(GetPaginatedProvincesQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<ProvinceResponse>> GetActivePaginatedAsync(GetPaginatedProvincesQuery query, CancellationToken cancellationToken);
    Task<List<ProvinceResponse>> GetByRepublicIdAsync(GetProvincesByRepublicIdQuery query, CancellationToken cancellationToken);
    Task ChangeStatusAsync(Guid id, CancellationToken cancellationToken);
}

