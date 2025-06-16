using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Buildings.Models.Commands;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Application.Common.Models;

namespace ArtsakhApp.Application.Buildings;
public interface IBuildingService
{
    Task<Guid> CreateBuildingAsync(ParsedCreateBuildingRequest request, CancellationToken cancellationToken);
    Task UpdateBuildingAsync(ParsedUpdateBuildingRequest request, CancellationToken cancellationToken);
    Task<BuildingResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<BuildingResponse>> GetAllPaginatedAsync(
        GetPaginatedBuildingsQuery query,
        CancellationToken cancellationToken);
    Task<List<BuildingResponse>> GetUserBuildingsAsync(
       GetUserBuildingsQuery query,
       CancellationToken cancellationToken);
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
}
