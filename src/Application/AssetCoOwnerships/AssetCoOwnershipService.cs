using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.AssetCoOwnerships.Models;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public class AssetCoOwnershipService(
    IApplicationDbContext context) : IAssetCoOwnershipService
{
    public async Task CreateAssetCoOwnershipsAsync(CreateAssetCoOwnershipRequest request, CancellationToken cancellationToken)
    {
        var coOwners = await context.People
         .AsNoTracking()
         .Where(x => request.CoOwnerIds.Contains(x.Id)) 
         .ToListAsync(cancellationToken);

        var assetCoOwnerships = coOwners.Select(coOwner => new AssetCoOwnership
        {
            PersonId = coOwner.Id,
            AssetId = request.AssetId, 
            AssetType = AssetType.Building, 
            OwnershipPercentage = request.OwnershipPercentage
        }).ToList();

        await context.AssetCoOwnerships.AddRangeAsync(assetCoOwnerships, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAssetCoOwnershipsAsync(DeleteAssetCoOwnershipRequest request, CancellationToken cancellationToken)
    {
        var coOwnersToRemove = await context.AssetCoOwnerships
            .Where(x => x.AssetId == request.AssetId &&
                        x.AssetType == request.AssetType &&
                        request.CoOwnerIds.Contains(x.PersonId))
            .ToListAsync(cancellationToken);

        if (coOwnersToRemove.Count != 0)
        {
            context.AssetCoOwnerships.RemoveRange(coOwnersToRemove);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
