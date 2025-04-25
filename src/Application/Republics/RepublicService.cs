using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Republics.Models;
using ArtsakhApp.Application.Republics.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics;
public class RepublicService(
    IApplicationDbContext context) : IRepublicService
{
    public async Task<Guid> CreateAsync(CreateRepublicRequest request, CancellationToken cancellationToken)
    {
        var republic = new Republic
        {
            Name = request.Name,
            RepublicType = RepublicType.Another
        };

        await context.Republics.AddAsync(republic);
        await context.SaveChangesAsync(cancellationToken);

        return republic.Id;
    }

    public async Task UpdateAsync(UpdateRepublicRequest request, CancellationToken cancellationToken)
    {
        var republic = await context.Republics.FindAsync(request.Id, cancellationToken) 
            ?? throw new NotFoundException("Republic not found");

        republic.Name = request.Name;
        republic.RepublicType = request.RepublicType;

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepublicResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var republic = await context.Republics
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken) ?? throw new NotFoundException("Republic not found");

        return MapToResponse(republic);
    }

    public async Task<PaginatedList<RepublicResponse>> GetAllPaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        return await context.Republics.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => MapToResponse(r))
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<PaginatedList<RepublicResponse>> GetActivePaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        return await context.Republics
            .AsNoTracking()
            .Where(r => r.DisableTime == null)
            .OrderBy(r => r.Name)
            .Select(r => MapToResponse(r))
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }
    public async Task DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        var republic = await context.Republics.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Republic not found");

        republic.DisableTime = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
    }

    private static RepublicResponse MapToResponse(Republic republic) => new()
    {
        Id = republic.Id,
        Name = republic.Name,
        RepublicType = republic.RepublicType,
        DisableTime = republic.DisableTime
    };
}
