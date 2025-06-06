using ArtsakhApp.Application.AssetCoOwnerships.Models;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public interface IAssetCoOwnershipService
{
    Task CreateAssetCoOwnershipsAsync(CreateAssetCoOwnershipRequest request, CancellationToken cancellationToken);
    Task CreateAssetCoOwnershipsWithPercentagesAsync(UpsertAssetCoOwnershipWithPercentageRequest request, CancellationToken cancellationToken);
    Task UpdateAssetCoOwnershipsWithPercentagesAsync(UpsertAssetCoOwnershipWithPercentageRequest request, CancellationToken cancellationToken);
    Task DeleteAssetCoOwnershipsAsync(DeleteAssetCoOwnershipRequest request, CancellationToken cancellationToken);
    Task DeleteAssetCoOwnershipAsync(Guid id, CancellationToken cancellationToken);
}
