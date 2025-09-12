using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Communities.Models.Commands;
using ArtsakhApp.Application.Communities.Models.Queries;
using ArtsakhApp.Application.Communities.Models.Responses;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities;
public class CommunityService(
    IApplicationDbContext context) : ICommunityService
{
    public async Task<Guid> CreateAsync(CreateCommunityCommand request, CancellationToken cancellationToken)
    {
        var community = new Community
        {
            ProvinceId = request.ProvinceId,
            CommunityType = request.CommunityType,
            CommunityContents = [.. request.CommunityContents.Select(c => new CommunityContent
            {
                Name = c.Name,
                Language = c.Language
            })],
        };

        await context.Communities.AddAsync(community, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return community.Id;
    }

    public async Task UpdateAsync(UpdateCommunityCommand request, CancellationToken cancellationToken)
    {
        var community = await context.Communities
           .Include(c => c.CommunityContents)
           .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
           ?? throw new NotFoundException(nameof(Community), request.Id);

        community.ProvinceId = request.ProvinceId;
        community.CommunityType = request.CommunityType;

        foreach (var translation in request.CommunityContents)
        {
            var content = community.CommunityContents.FirstOrDefault(c => c.Language == translation.Language);
            if (content != null)
            {
                content.Name = translation.Name;
            }
            else
            {
                community.CommunityContents.Add(new CommunityContent
                {
                    Language = translation.Language,
                    Name = translation.Name
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<CommunityDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var community = await context.Communities
           .AsNoTracking()
           .Where(c => c.Id == id)
           .Select(c => new CommunityDetailResponse
           {
               Id = c.Id,
               ProvinceId = c.ProvinceId,
               RepublicId = c.Province.RepublicId,
               CommunityType = c.CommunityType,
               CommunityContents = c.CommunityContents
                    .Select(c => new ContentRequest
                    {
                        Language = c.Language,
                        Name = c.Name
                    }).ToList()
           })
           .FirstOrDefaultAsync(cancellationToken);

        return community ?? throw new NotFoundException(nameof(Community), id);
    }

    public async Task<PaginatedList<CommunityResponse>> GetAllPaginatedAsync(GetPaginatedCommunitiesQuery query, CancellationToken cancellationToken)
    {
        return await context.Communities
            .AsNoTracking()
            .Where(c => c.CommunityContents.Any(cc => cc.Language == query.Language))
            .Select(c => new CommunityResponse
            {
                Id = c.Id,
                CommunityType = c.CommunityType,
                DisableTime = c.DisableTime,
                Name = c.CommunityContents
                    .Where(cc => cc.Language == query.Language)
                    .Select(cc => cc.Name)
                    .FirstOrDefault(),
                ProvinceName = c.Province.ProvinceContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
                RepublicName = c.Province.Republic.RepublicContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
            })
            .OrderBy(p => p.Name)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<PaginatedList<CommunityResponse>> GetActivePaginatedAsync(GetPaginatedCommunitiesQuery query, CancellationToken cancellationToken)
    {
        return await context.Communities
           .AsNoTracking()
           .Where(p => p.DisableTime == null && p.CommunityContents.Any(c => c.Language == query.Language))
           .Select(p => new CommunityResponse
           {
               Id = p.Id,
               DisableTime = p.DisableTime,
               CommunityType = p.CommunityType,
               Name = p.CommunityContents
                   .Where(c => c.Language == query.Language)
                   .Select(c => c.Name)
                   .FirstOrDefault(),
               ProvinceName = p.Province.ProvinceContents
                   .Where(c => c.Language == query.Language)
                   .Select(c => c.Name)
                   .FirstOrDefault(),
               RepublicName = p.Province.Republic.RepublicContents
                   .Where(c => c.Language == query.Language)
                   .Select(c => c.Name)
                   .FirstOrDefault(),
           })
           .OrderBy(p => p.Name)
           .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<List<CommunityResponse>> GetByProvinceIdAsync(GetCommunitiesByProvinceIdQuery query, CancellationToken cancellationToken)
    {
        return await context.Communities
           .AsNoTracking()
           .Where(p => p.ProvinceId == query.ProvinceId && p.DisableTime == null)
           .Select(p => new CommunityResponse
           {
               Id = p.Id,
               Name = p.CommunityContents
                   .Where(c => c.Language == query.Language)
                   .Select(c => c.Name)
                   .FirstOrDefault(),
           })
           .OrderBy(p => p.Name)
           .ToListAsync(cancellationToken);
    }

    public async Task<List<CommunityResponse>> GetByCommunityTypeAsync(GetCommunitiesByCommunityTypeQuery query, CancellationToken cancellationToken)
    {
        return await context.Communities
            .AsNoTracking()
            .Where(c => c.CommunityType == query.CommunityType
                     && c.DisableTime == null
                     && c.CommunityContents.Any(cc => cc.Language == query.Language))
            .Select(c => new CommunityResponse
            {
                Id = c.Id,
                Name = c.CommunityContents
                    .Where(cc => cc.Language == query.Language)
                    .Select(cc => cc.Name)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(Guid id, CancellationToken cancellationToken)
    {
        var community = await context.Communities.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Community), id);

        if (!community.DisableTime.HasValue)
        {
            if (context.Addresses.Any(a => a.CommunityId == id))
            {
                throw new InvalidOperationException(
                    "Cannot disable community because it has connected addresses.");
            }

            community.DisableTime = DateTime.UtcNow;
        }
        else
        {
            community.DisableTime = null;
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}

