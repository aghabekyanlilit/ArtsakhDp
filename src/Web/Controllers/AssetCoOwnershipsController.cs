using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Domain._Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class AssetCoOwnershipsController(IAssetCoOwnershipService assetCoOwnershipService) : ApiControllerBase
{
    [HttpPost("update-co-ownerships")]
    public async Task<IActionResult> UpdateAssetCoOwnershipsWithPercentages(
        [FromBody] UpsertAssetCoOwnershipWithPercentageCommand request, CancellationToken cancellationToken)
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

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RemoveCoOwner(
       [FromBody] RemoveCoOwnerCommand request,
       CancellationToken cancellationToken)
    {
        await assetCoOwnershipService.RemoveCoOwnerAsync(request, cancellationToken);
        return NoContent();
    }
}
