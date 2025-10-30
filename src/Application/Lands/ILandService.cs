using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public interface ILandService
{
    Task<Guid> CreateAsync(CreateLandCommand request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateLandCommand request, CancellationToken cancellationToken);
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);

    //queries
    Task<LandResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<LandInfoResponse>> GetPaginatedAsync(
        GetPaginatedLandsQuery query,
        CancellationToken cancellationToken);
    Task<List<LandResponse>> GetUserLandsAsync(
        GetUserLandsQuery query,
        CancellationToken cancellationToken);
    Task<List<CoOwnedLandResponse>> GetCoOwnedLandsAsync(
      GetCoOwnedLandsQuery query,
      CancellationToken cancellationToken);

    Task<List<LandResponse>> GetFamilyLandsAsync(
        GetFamilyLandsQuery query, 
        CancellationToken cancellationToken);

    Task<MemoryStream?> ExportLandsAsync(GetPaginatedLandsQuery query, CancellationToken cancellationToken);
}

