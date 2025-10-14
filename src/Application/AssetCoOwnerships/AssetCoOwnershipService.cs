using System.Reflection.Metadata;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public class AssetCoOwnershipService(IApplicationDbContext context) : IAssetCoOwnershipService
{
    public async Task CreateAssetCoOwnershipsAsync(CreateAssetCoOwnershipCommand request, CancellationToken cancellationToken)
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

    public async Task CreateAssetCoOwnershipsWithPercentagesAsync(UpsertAssetCoOwnershipWithPercentageCommand request, CancellationToken cancellationToken)
    {
        if (request.CoOwners == null || request.CoOwners.Count == 0)
            return;

        var coOwnerIds = request.CoOwners.Select(x => x.CoOwnerId).Distinct().ToList();
        var coOwners = await GetCoOwnersAsync(coOwnerIds, cancellationToken);

        //var totalOwnership = request.CoOwners.Sum(x => x.OwnershipPercentage);
        //if (totalOwnership > 100m)
        //    throw new InvalidOperationException("Total ownership percentage exceeds 100%.");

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

    public async Task UpdateAssetCoOwnershipsWithPercentagesAsync(UpsertAssetCoOwnershipWithPercentageCommand request, CancellationToken cancellationToken)
    {
        var existingOwnerships = await context.AssetCoOwnerships
            .Where(x => x.AssetId == request.AssetId && x.AssetType == request.AssetType)
            .ToListAsync(cancellationToken);

        var coOwnerIds = request.CoOwners
            .Select(x => x.CoOwnerId)
            .Distinct()
            .ToList();

        var updatedPersonIds = coOwnerIds.ToHashSet();

        var toRemove = existingOwnerships
            .Where(x => !updatedPersonIds.Contains(x.PersonId))
            .ToList();

        var totalAfterUpdate = existingOwnerships.Count - toRemove.Count + coOwnerIds.Count(id => !existingOwnerships.Any(e => e.PersonId == id));
        if (totalAfterUpdate > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to this asset.");

        if (toRemove.Count != 0)
            context.AssetCoOwnerships.RemoveRange(toRemove);

        foreach (var coOwner in request.CoOwners)
        {
            var existing = existingOwnerships.FirstOrDefault(x => x.PersonId == coOwner.CoOwnerId);
            if (existing != null)
            {
                existing.OwnershipPercentage = coOwner.OwnershipPercentage;
            }
            else
            {
                context.AssetCoOwnerships.Add(new AssetCoOwnership
                {
                    AssetId = request.AssetId,
                    AssetType = request.AssetType,
                    PersonId = coOwner.CoOwnerId,
                    OwnershipPercentage = coOwner.OwnershipPercentage
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAssetCoOwnershipsAsync(DeleteAssetCoOwnershipCommand request, CancellationToken cancellationToken)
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

    public async Task DeleteAssetCoOwnershipAsync(Guid id, CancellationToken cancellationToken)
    {
        var ownership = await context.AssetCoOwnerships
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (ownership != null)
        {
            context.AssetCoOwnerships.Remove(ownership);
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
