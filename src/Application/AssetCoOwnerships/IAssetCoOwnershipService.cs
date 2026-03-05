using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships;
public interface IAssetCoOwnershipService
{
    Task CreateAssetCoOwnershipsAsync(
        CreateAssetCoOwnershipCommand request,  
        CancellationToken cancellationToken);
    Task CreateAssetCoOwnershipsWithPercentagesAsync(
        UpsertAssetCoOwnershipWithPercentageCommand request,
        CancellationToken cancellationToken);
    Task UpdateCoOwnersAsync(
       Guid assetId,
       List<Guid> newCoOwnerIds,
       AssetType assetType,
       Guid assetOwnerPersonId,
       CancellationToken cancellationToken);
    Task UpdateAssetCoOwnershipsWithPercentagesAsync(
        UpsertAssetCoOwnershipWithPercentageCommand request, 
        CancellationToken cancellationToken);
    Task DeleteAssetCoOwnershipsAsync(
        DeleteAssetCoOwnershipCommand request, 
        CancellationToken cancellationToken);
    Task DeleteAssetCoOwnershipAsync(
        Guid id, 
        CancellationToken cancellationToken);
    Task ValidateAndCheckCoOwnersAsync(
       Guid assetId,
       AssetType assetType,
       List<Guid> coOwnerIds,
       CancellationToken cancellationToken);
    Task RemoveCoOwnerAsync(
        RemoveCoOwnerCommand request, 
        CancellationToken cancellationToken);
}
