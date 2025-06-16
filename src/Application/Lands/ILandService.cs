using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;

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
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
}

