using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Communities.Models;
using ArtsakhApp.Application.Communities.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities;
public class CommunityService(
    IApplicationDbContext context) : ICommunityService
{
    public async Task<Guid> CreateAsync(CreateCommunityRequest request, CancellationToken cancellationToken)
    {
        var community = new Community
        {
            Name = request.Name,
            ProvinceId = request.ProvinceId,
            CommunityType = request.CommunityType
        };

        await context.Communities.AddAsync(community, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return community.Id;
    }

    public async Task UpdateAsync(UpdateCommunityRequest request, CancellationToken cancellationToken)
    {
        var community = await context.Communities.FindAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Community not found");

        community.Name = request.Name;
        community.ProvinceId = request.ProvinceId;
        community.CommunityType = request.CommunityType;    

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<CommunityResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var community = await context.Communities
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken) ?? throw new NotFoundException("Community not found");

        return MapToResponse(community);
    }

    public async Task<PaginatedList<CommunityResponse>> GetAllPaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        return await context.Communities.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => MapToResponse(c))
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<PaginatedList<CommunityResponse>> GetActivePaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        return await context.Communities
            .AsNoTracking()
            .Where(c => c.DisableTime == null)
            .OrderBy(c => c.Name)
            .Select(c => MapToResponse(c))
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<List<CommunityResponse>> GetByProvinceIdAsync(Guid provinceId, CancellationToken cancellationToken)
    {
        return await context.Communities
            .AsNoTracking()
            .Where(c => c.ProvinceId == provinceId && c.DisableTime == null)
            .Select(c => MapToResponse(c))
            .ToListAsync(cancellationToken);
    }

    public async Task DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        var community = await context.Communities.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Community not found");

        community.DisableTime = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<CommunityResponse>> GetByCommunityTypeAsync(CommunityType communityType, CancellationToken cancellationToken)
    {
        return await context.Communities
            .AsNoTracking()
            .Where(c => c.CommunityType == communityType && c.DisableTime == null)
            .Select(c => MapToResponse(c))
            .ToListAsync(cancellationToken);
    }

    private static CommunityResponse MapToResponse(Community community) => new()
    {
        Id = community.Id,
        Name = community.Name,
        ProvinceId = community.ProvinceId,
        DisableTime = community.DisableTime
    };
}

