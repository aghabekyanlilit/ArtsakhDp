using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public class AssetCoOwnershipService(
    IApplicationDbContext context, 
    IPersonCommandService personCommandService) : IAssetCoOwnershipService
{
    public async Task CreateAssetCoOwnershipsAsync(CreateAssetCoOwnershipCommand request, CancellationToken cancellationToken)
    {
        var coOwners = await GetCoOwnersAsync(request.CoOwnerIds, cancellationToken);

        var invalidCoOwner = coOwners.FirstOrDefault(c => c.Id == request.AssetOwnerPersonId);
        if (invalidCoOwner != null)
            throw new RestApiResponseException("The property owner cannot be added as a co-owner.");

        var assetCoOwnerships = coOwners.Select(coOwner => new AssetCoOwnership
        {
            PersonId = coOwner.Id,
            AssetId = request.AssetId,
            AssetType = request.AssetType
        }).ToList();

        await context.AssetCoOwnerships.AddRangeAsync(assetCoOwnerships, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task CreateAssetCoOwnershipsWithPercentagesAsync(
        UpsertAssetCoOwnershipWithPercentageCommand request, 
        CancellationToken cancellationToken)
    {
        if (request.CoOwners == null || request.CoOwners.Count == 0)
            return;

        var coOwnerIds = request.CoOwners.Select(x => x.CoOwnerId).Distinct().ToList();

        if (coOwnerIds.Contains(request.AssetOwnerPersonId))
            throw new RestApiResponseException("The property owner cannot be added as a co-owner.");

        await ValidateAndCheckCoOwnersAsync(request.AssetId, request.AssetType, coOwnerIds, cancellationToken);

        var coOwners = await GetCoOwnersAsync(coOwnerIds, cancellationToken);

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

    public async Task UpdateCoOwnersAsync(
        Guid assetId,
        List<Guid> newCoOwnerIds,
        AssetType assetType,
        Guid assetOwnerPersonId,
        CancellationToken cancellationToken)
    {
        var existingCoOwnerIds = await context.AssetCoOwnerships
            .Where(x => x.AssetId == assetId && x.AssetType == assetType)
            .Select(x => x.PersonId)
            .ToListAsync(cancellationToken);

        var toAdd = newCoOwnerIds.Except(existingCoOwnerIds).ToList();
        var toRemove = existingCoOwnerIds.Except(newCoOwnerIds).ToList();

        var totalAfterChange = existingCoOwnerIds.Count - toRemove.Count + toAdd.Count;
        if (totalAfterChange > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException(
                $"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a {assetType.ToString().ToLower()}.");

        if (toRemove.Count > 0)
        {
            var deleteRequest = new DeleteAssetCoOwnershipCommand
            {
                AssetId = assetId,
                AssetType = assetType,
                CoOwnerIds = toRemove
            };
            await DeleteAssetCoOwnershipsAsync(deleteRequest, cancellationToken);
        }

        if (toAdd.Count > 0)
        {
            if (toAdd.Contains(assetOwnerPersonId))
                throw new RestApiResponseException("The property owner cannot be added as a co-owner.");

            var createRequest = new CreateAssetCoOwnershipCommand
            {
                AssetId = assetId,
                AssetType = assetType,
                CoOwnerIds = toAdd
            };

            await CreateAssetCoOwnershipsAsync(createRequest, cancellationToken);
        }
    }

    public async Task UpdateAssetCoOwnershipsWithPercentagesAsync(
        UpsertAssetCoOwnershipWithPercentageCommand request, 
        CancellationToken cancellationToken)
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
            if (coOwner.CoOwnerId == request.AssetOwnerPersonId)
                throw new RestApiResponseException("The property owner cannot be added as a co-owner.");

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

    public async Task ValidateAndCheckCoOwnersAsync(
        Guid assetId,
        AssetType assetType,
        List<Guid> coOwnerIds,
        CancellationToken cancellationToken)
    {
        if (coOwnerIds == null || coOwnerIds.Count == 0)
            return;

        var existingCount = await context.AssetCoOwnerships
            .CountAsync(x => x.AssetId == assetId && x.AssetType == assetType, cancellationToken);

        var total = existingCount + coOwnerIds.Count;

        if (total > ConstantVariables.MaxCoOwnersPerAsset)
        {
            throw new RestApiResponseException(
                $"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to an asset.");
        }
    }

    public async Task RemoveCoOwnerAsync(RemoveCoOwnerCommand request, CancellationToken cancellationToken)
    {
        if (request.AssetId != null)
        {
            var coOwnership = await context.AssetCoOwnerships
               .FirstOrDefaultAsync(x => x.AssetId == request.AssetId &&
               x.AssetType == request.AssetType &&
               x.PersonId == request.CoOwnerId, cancellationToken);

            if (coOwnership != null)
            {
                context.AssetCoOwnerships.Remove(coOwnership);
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        await personCommandService.DeleteIfOrphanAsync(request.CoOwnerId, cancellationToken);
    }
}
