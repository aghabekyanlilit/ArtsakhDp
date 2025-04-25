using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Provinces.Models;
using ArtsakhApp.Application.Provinces.Responses;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.Provinces;
public class ProvinceService(
    IApplicationDbContext context) : IProvinceService
{
    public async Task<Guid> CreateAsync(CreateProvinceRequest request, CancellationToken cancellationToken)
    {
        var province = new Province
        {
            Name = request.Name,
            RepublicId = request.RepublicId
        };

        await context.Provinces.AddAsync(province, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return province.Id;
    }

    public async Task UpdateAsync(UpdateProvinceRequest request, CancellationToken cancellationToken)
    {
        var province = await context.Provinces.FindAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Province not found");

        province.Name = request.Name;
        province.RepublicId = request.RepublicId;

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProvinceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var province = await context.Provinces
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException("Province not found");

        return MapToResponse(province);
    }

    public async Task<PaginatedList<ProvinceResponse>> GetAllPaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        return await context.Provinces
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => MapToResponse(p))
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<PaginatedList<ProvinceResponse>> GetActivePaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        return await context.Provinces
            .AsNoTracking()
            .Where(p => p.DisableTime == null)
            .OrderBy(p => p.Name)
            .Select(p => MapToResponse(p))
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        var province = await context.Provinces.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Province not found");

        province.DisableTime = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
    }
    public async Task<List<ProvinceResponse>> GetByRepublicIdAsync(
        Guid republicId,
        CancellationToken cancellationToken)
    {
        return await context.Provinces
            .AsNoTracking()
            .Where(p => p.RepublicId == republicId && p.DisableTime == null)
            .OrderBy(p => p.Name)
            .Select(p => MapToResponse(p))
            .ToListAsync(cancellationToken);
    }

    private static ProvinceResponse MapToResponse(Province province) => new()
    {
        Id = province.Id,
        Name = province.Name,
        RepublicId = province.RepublicId,
        DisableTime = province.DisableTime
    };
}

