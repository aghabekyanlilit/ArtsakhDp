using ArtsakhApp.Domain.Common;
using ArtsakhApp.WebIdentity.Identity.Auth;
using ArtsakhApp.WebIdentity.Users.Models;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.WebIdentity.Controllers;

public class AuthController(
    IAuthService authService) : ApiControllerBase
{
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await authService.ChangePasswordAsync(request, cancellationToken);
        return Ok();
    }

    [HttpPut("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }
}
