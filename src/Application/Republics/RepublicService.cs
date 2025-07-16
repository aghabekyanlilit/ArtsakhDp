using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Republics.Models.Commands;
using ArtsakhApp.Application.Republics.Models.Queries;
using ArtsakhApp.Application.Republics.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics;
public class RepublicService(
    IApplicationDbContext context) : IRepublicService
{
    public async Task<Guid> CreateAsync(CreateRepublicCommand request, CancellationToken cancellationToken)
    {
        var republic = new Republic
        {
            RepublicType = request.RepublicType,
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

        republic.RepublicType = request.RepublicType;

        var content = republic.RepublicContents.FirstOrDefault(c => c.Language == request.Language);
        if (content is not null)
        {
            content.Name = request.Name;
        }
        else
        {
            republic.RepublicContents.Add(new RepublicContent
            {
                Name = request.Name,
                Language = request.Language
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepublicResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        var republic = await context.Republics
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RepublicResponse
            {
                Id = r.Id,
                Name = r.RepublicContents
                    .Where(c => c.Language == language)
                    .Select(c => c.Name)
                    .FirstOrDefault(),
                RepublicType = r.RepublicType,
                DisableTime = r.DisableTime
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

        if (query.ExcludeArtsakh)
        {
            republicsQuery = republicsQuery.Where(r => r.RepublicType != RepublicType.Artsakh);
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
    public async Task DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        var republic = await context.Republics.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Republic), id);

        republic.DisableTime = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
    }
}
