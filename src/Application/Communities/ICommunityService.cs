using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Communities.Models.Commands;
using ArtsakhApp.Application.Communities.Models.Queries;
using ArtsakhApp.Application.Communities.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities;
public interface ICommunityService
{
    Task<Guid> CreateAsync(CreateCommunityCommand request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateCommunityCommand request, CancellationToken cancellationToken);
    Task<CommunityResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<CommunityResponse>> GetAllPaginatedAsync(GetPaginatedCommunitiesQuery query, CancellationToken cancellationToken);
    Task<PaginatedList<CommunityResponse>> GetActivePaginatedAsync(GetPaginatedCommunitiesQuery query, CancellationToken cancellationToken);
    Task<List<CommunityResponse>> GetByProvinceIdAsync(GetCommunitiesByProvinceIdQuery query, CancellationToken cancellationToken);
    Task<List<CommunityResponse>> GetByCommunityTypeAsync(GetCommunitiesByCommunityTypeQuery query, CancellationToken cancellationToken);
    Task DisableAsync(Guid id, CancellationToken cancellationToken);
}
