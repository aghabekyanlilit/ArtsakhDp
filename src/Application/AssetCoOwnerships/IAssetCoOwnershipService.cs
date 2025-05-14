using ArtsakhApp.Application.AssetCoOwnerships.Models;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public interface IAssetCoOwnershipService
{
    Task CreateAssetCoOwnershipsAsync(CreateAssetCoOwnershipRequest request, CancellationToken cancellationToken);
    Task CreateAssetCoOwnershipsWithPercentagesAsync(CreateAssetCoOwnershipWithPercentageRequest request, CancellationToken cancellationToken);
    Task DeleteAssetCoOwnershipsAsync(DeleteAssetCoOwnershipRequest request, CancellationToken cancellationToken);
}
