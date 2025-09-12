using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Provinces.Models.Commands;
using ArtsakhApp.Application.Provinces.Models.Queries;
using ArtsakhApp.Application.Provinces.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Provinces;
public class ProvinceService(
    IApplicationDbContext context) : IProvinceService
{
    public async Task<Guid> CreateAsync(CreateProvinceCommand request, CancellationToken cancellationToken)
    {
        var province = new Province
        {
            RepublicId = request.RepublicId,
            ProvinceContents = [.. request.ProvinceContents.Select(c => new ProvinceContent
            {
                Name = c.Name,
                Language = c.Language
            })]
        };

        await context.Provinces.AddAsync(province, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return province.Id;
    }

    public async Task UpdateAsync(UpdateProvinceCommand request, CancellationToken cancellationToken)
    {
        var province = await context.Provinces
           .Include(r => r.ProvinceContents)
           .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
           ?? throw new NotFoundException(nameof(Province), request.Id);

        province.RepublicId = request.RepublicId;

        foreach (var translation in request.ProvinceContents)
        {
            var content = province.ProvinceContents.FirstOrDefault(c => c.Language == translation.Language);
            if (content != null)
            {
                content.Name = translation.Name;
            }
            else
            {
                province.ProvinceContents.Add(new ProvinceContent
                {
                    Language = translation.Language,
                    Name = translation.Name
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProvinceDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var province = await context.Provinces
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ProvinceDetailResponse
            {
                Id = r.Id,
                RepublicId = r.RepublicId,
                ProvinceContents = r.ProvinceContents
                    .Select(c => new ContentRequest
                    {
                        Language = c.Language,
                        Name = c.Name
                    }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return province ?? throw new NotFoundException(nameof(Province), id);
    }

    public async Task<PaginatedList<ProvinceResponse>> GetAllPaginatedAsync(GetPaginatedProvincesQuery query, CancellationToken cancellationToken)
    {
        return await context.Provinces
            .AsNoTracking()
            .Where(p => p.ProvinceContents.Any(c => c.Language == query.Language))
            .Select(p => new ProvinceResponse
            {
                Id = p.Id,
                DisableTime = p.DisableTime,
                Name = p.ProvinceContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
                RepublicName = p.Republic.RepublicContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
            })
            .OrderBy(p => p.Name)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<PaginatedList<ProvinceResponse>> GetActivePaginatedAsync(GetPaginatedProvincesQuery query, CancellationToken cancellationToken)
    {
        return await context.Provinces
            .AsNoTracking()
            .Where(p => p.DisableTime == null && p.ProvinceContents.Any(c => c.Language == query.Language))
            .Select(p => new ProvinceResponse
            {
                Id = p.Id,
                DisableTime = p.DisableTime,
                Name = p.ProvinceContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
                RepublicName = p.Republic.RepublicContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
            })
            .OrderBy(p => p.Name)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task ChangeStatusAsync(Guid id, CancellationToken cancellationToken)
    {
        var province = await context.Provinces.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Province), id);

        if (!province.DisableTime.HasValue)
        {
            if (context.Addresses.Any(a => a.ProvinceId == id))
            {
                throw new InvalidOperationException(
                    "Cannot disable province because it has connected addresses.");
            }

            province.DisableTime = DateTime.UtcNow;
        }
        else
        {
            province.DisableTime = null;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<ProvinceResponse>> GetByRepublicIdAsync(
        GetProvincesByRepublicIdQuery query,
        CancellationToken cancellationToken)
    {
        return await context.Provinces
            .AsNoTracking()
            .Where(p => p.RepublicId == query.RepublicId && p.DisableTime == null)
            .Select(p => new ProvinceResponse
            {
                 Id = p.Id,
                 Name = p.ProvinceContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
            })
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }
}

