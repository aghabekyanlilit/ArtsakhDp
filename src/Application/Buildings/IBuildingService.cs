using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Buildings.Models.Commands;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public interface IBuildingService
{
    Task<Guid> CreateBuildingAsync(CreateBuildingCommand request, CancellationToken cancellationToken);
    Task UpdateBuildingAsync(UpdateBuildingCommand request, CancellationToken cancellationToken);
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
    Task<BuildingResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<BuildingInfoResponse>> GetAllPaginatedAsync(
        GetPaginatedBuildingsQuery query,
        CancellationToken cancellationToken);
    Task<List<BuildingResponse>> GetUserBuildingsAsync(
       GetUserBuildingsQuery query,
       CancellationToken cancellationToken);
    Task<List<CoOwnedBuildingResponse>> GetCoOwnedBuildingsAsync(
        GetCoOwnedBuildingsQuery query,
        CancellationToken cancellationToken);
    Task<List<BuildingResponse>> GetFamilyBuildingsAsync(
        GetFamilyBuildingsQuery query, 
        CancellationToken cancellationToken);

    Task<MemoryStream?> ExportBuildingsAsync(GetPaginatedBuildingsQuery query, CancellationToken cancellationToken);
}
