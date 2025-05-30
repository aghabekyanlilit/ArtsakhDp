using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Lands.Models;
using ArtsakhApp.Application.Lands.Responses;

namespace ArtsakhApp.Application.Lands;
public interface ILandService
{
    Task<Guid> CreateAsync(ParsedCreateLandRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(ParsedUpdateLandRequest request, CancellationToken cancellationToken);
    Task<LandResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<LandResponse>> GetAllPaginatedAsync(
        GetPaginatedLandsQuery query,
        CancellationToken cancellationToken);

    Task<List<LandResponse>> GetUserLandsAsync(
        GetUserLandsQuery query,
        CancellationToken cancellationToken);
}

