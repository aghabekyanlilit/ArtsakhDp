using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.AssetCoOwnerships.Models;
using ArtsakhApp.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class AssetCoOwnershipsController(IAssetCoOwnershipService assetCoOwnershipService) : ApiControllerBase
{
    [HttpPost("update-co-ownerships")]
    public async Task<IActionResult> UpdateAssetCoOwnershipsWithPercentages(
    [FromBody] UpsertAssetCoOwnershipWithPercentageRequest request, CancellationToken cancellationToken)
    {
        await assetCoOwnershipService.UpdateAssetCoOwnershipsWithPercentagesAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("delete-co-ownership/{id:guid}")]
    public async Task<IActionResult> DeleteAssetCoOwnership(Guid id, CancellationToken cancellationToken)
    {
        await assetCoOwnershipService.DeleteAssetCoOwnershipAsync(id, cancellationToken);
        return NoContent();
    }
}
