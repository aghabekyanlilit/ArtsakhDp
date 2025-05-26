using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Communities.Models;
using ArtsakhApp.Application.Communities.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities;
public interface ICommunityService
{
    Task<Guid> CreateAsync(CreateCommunityRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateCommunityRequest request, CancellationToken cancellationToken);
    Task<CommunityResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<CommunityResponse>> GetAllPaginatedAsync(GetPaginatedCommunitiesQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<CommunityResponse>> GetActivePaginatedAsync(GetPaginatedCommunitiesQuery query, CancellationToken cancellationToken);
    Task<List<CommunityResponse>> GetByProvinceIdAsync(GetCommunitiesByProvinceIdQuery query, CancellationToken cancellationToken);
    Task<List<CommunityResponse>> GetByCommunityTypeAsync(GetCommunitiesByCommunityTypeQuery query, CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}
