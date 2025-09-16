using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Republics.Models.Commands;
using ArtsakhApp.Application.Republics.Models.Queries;
using ArtsakhApp.Application.Republics.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Azure.Core;

namespace ArtsakhApp.Application.Republics;
public class RepublicService(
    IApplicationDbContext context) : IRepublicService
{
    public async Task<Guid> CreateAsync(CreateRepublicCommand request, CancellationToken cancellationToken)
    {
        var republic = new Republic
        {
            RepublicType = RepublicType.Another,
            RepublicContents = [.. request.RepublicContents.Select(c => new RepublicContent
            {
                Name = c.Name,
                Language = c.Language
            })]
        };

        await context.Republics.AddAsync(republic, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return republic.Id;
    }

    public async Task UpdateAsync(UpdateRepublicCommand request, CancellationToken cancellationToken)
    {
        var republic = await context.Republics
            .Include(r => r.RepublicContents)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Republic), request.Id);

        foreach (var translation in request.RepublicContents)
        {
            var content = republic.RepublicContents.FirstOrDefault(c => c.Language == translation.Language);
            if (content != null)
            {
                content.Name = translation.Name;
            }
            else
            {
                republic.RepublicContents.Add(new RepublicContent
                {
                    Language = translation.Language,
                    Name = translation.Name
                }); 
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepublicDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var republic = await context.Republics
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RepublicDetailResponse
            {
                Id = r.Id,
                RepublicContents = r.RepublicContents
                .Select(c => new ContentRequest
                {
                    Language = c.Language,
                    Name = c.Name
                })
                .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return republic ?? throw new NotFoundException(nameof(Republic), id);
    }

    public async Task<PaginatedList<RepublicResponse>> GetAllPaginatedAsync(
      GetPaginatedRepublicsQuery query,
      CancellationToken cancellationToken)
    {
        return await context.Republics
            .AsNoTracking()
            .Where(r => r.RepublicContents.Any(c => c.Language == query.Language))
            .Select(r => new RepublicResponse
            {
                Id = r.Id,
                RepublicType = r.RepublicType,
                DisableTime = r.DisableTime,
                Name = r.RepublicContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault()
            })
            .OrderBy(r => r.Name)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<PaginatedList<RepublicResponse>> GetActivePaginatedAsync(
        GetPaginatedRepublicsQuery query,
        CancellationToken cancellationToken)
    {
        var republicsQuery = context.Republics
            .AsNoTracking()
            .Where(r => r.DisableTime == null && r.RepublicContents.Any(c => c.Language == query.Language));

        switch (query.Filter)
        {
            case RepublicFilter.ExcludeArtsakh:
                republicsQuery = republicsQuery.Where(r => r.RepublicType != RepublicType.Artsakh);
                break;

            case RepublicFilter.OnlyArtsakh:
                republicsQuery = republicsQuery.Where(r => r.RepublicType == RepublicType.Artsakh);
                break;

            case RepublicFilter.All:
            default:
                break;
        }

        return await republicsQuery
            .Select(r => new RepublicResponse
            {
                Id = r.Id,
                RepublicType = r.RepublicType,
                DisableTime = r.DisableTime,
                Name = r.RepublicContents
                    .Where(c => c.Language == query.Language)
                    .Select(c => c.Name)
                    .FirstOrDefault()
            })
            .OrderBy(x => x.Name)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }
    public async Task ChangeStatusAsync(Guid id, CancellationToken cancellationToken)
    {
        var republic = await context.Republics.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Republic), id);

        if (!republic.DisableTime.HasValue)
        {
            if (context.Addresses.Any(a => a.RepublicId == id))
            {
                throw new InvalidOperationException(
                    "Cannot disable republic because it has connected addresses.");
            }

            republic.DisableTime = DateTime.UtcNow;
        }
        else
        {
            republic.DisableTime = null;
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
