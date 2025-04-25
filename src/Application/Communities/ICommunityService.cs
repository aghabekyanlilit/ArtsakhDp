using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Communities.Models;
using ArtsakhApp.Application.Communities.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities;
public interface ICommunityService
{
    Task<Guid> CreateAsync(CreateCommunityRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateCommunityRequest request, CancellationToken cancellationToken);
    Task<CommunityResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<CommunityResponse>> GetAllPaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<CommunityResponse>> GetActivePaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken);
    Task<List<CommunityResponse>> GetByProvinceIdAsync(Guid provinceId, CancellationToken cancellationToken);
    Task<List<CommunityResponse>> GetByCommunityTypeAsync(CommunityType communityType, CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}
