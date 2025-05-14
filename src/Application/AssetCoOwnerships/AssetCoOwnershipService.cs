using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.AssetCoOwnerships.Models;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public class AssetCoOwnershipService(IApplicationDbContext context) : IAssetCoOwnershipService
{
    public async Task CreateAssetCoOwnershipsAsync(CreateAssetCoOwnershipRequest request, CancellationToken cancellationToken)
    {
        var coOwners = await GetCoOwnersAsync(request.CoOwnerIds, cancellationToken);

        var assetCoOwnerships = coOwners.Select(coOwner => new AssetCoOwnership
        {
            PersonId = coOwner.Id,
            AssetId = request.AssetId,
            AssetType = request.AssetType
        }).ToList();

        await context.AssetCoOwnerships.AddRangeAsync(assetCoOwnerships, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task CreateAssetCoOwnershipsWithPercentagesAsync(CreateAssetCoOwnershipWithPercentageRequest request, CancellationToken cancellationToken)
    {
        if (request.CoOwners == null || request.CoOwners.Count == 0)
            return;

        var coOwnerIds = request.CoOwners.Select(x => x.CoOwnerId).Distinct().ToList();
        var coOwners = await GetCoOwnersAsync(coOwnerIds, cancellationToken);

        var totalOwnership = request.CoOwners.Sum(x => x.OwnershipPercentage);
        if (totalOwnership > 100m)
            throw new InvalidOperationException("Total ownership percentage exceeds 100%.");

        var assetCoOwnerships = coOwners
            .Join(request.CoOwners,
                  person => person.Id,
                  input => input.CoOwnerId,
                  (person, input) => new AssetCoOwnership
                  {
                      PersonId = person.Id,
                      AssetId = request.AssetId,
                      AssetType = request.AssetType,
                      OwnershipPercentage = input.OwnershipPercentage
                  })
            .ToList();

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

    private async Task<List<Person>> GetCoOwnersAsync(List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
        return await context.People
            .AsNoTracking()
            .Where(x => coOwnerIds.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }
}
