using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public interface IAssetCoOwnershipService
{
    Task CreateAssetCoOwnershipsAsync(CreateAssetCoOwnershipCommand request, CancellationToken cancellationToken);
    Task CreateAssetCoOwnershipsWithPercentagesAsync(UpsertAssetCoOwnershipWithPercentageCommand request, CancellationToken cancellationToken);
    Task UpdateAssetCoOwnershipsWithPercentagesAsync(UpsertAssetCoOwnershipWithPercentageCommand request, CancellationToken cancellationToken);
    Task DeleteAssetCoOwnershipsAsync(DeleteAssetCoOwnershipCommand request, CancellationToken cancellationToken);
    Task DeleteAssetCoOwnershipAsync(Guid id, CancellationToken cancellationToken);
}
