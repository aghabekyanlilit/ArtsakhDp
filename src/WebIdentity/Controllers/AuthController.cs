using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.WebIdentity.Identity.AccountVerification;
using ArtsakhApp.WebIdentity.Identity.AccountVerification.Models.Commands;
using ArtsakhApp.WebIdentity.Identity.Auth;
using ArtsakhApp.WebIdentity.Identity.Auth.Models.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.WebIdentity.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class AuthController(
    IAuthService authService,
    IAccountVerificationService accountVerificationService) : ApiControllerBase
{
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        await authService.ChangePasswordAsync(request, cancellationToken);
        return Ok();
    }

    [HttpPut("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("send-code")]
    [ProducesResponseType(typeof(SmsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SmsResponse>> SendOneTimeCode(CancellationToken cancellationToken)
    {
        var response = await accountVerificationService.SendOneTimeCodeAsync(cancellationToken);
        return Ok(response);
    }

    [HttpPost("verify-code")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyOneTimeCode([FromBody] VerifyCodeCommand request, CancellationToken cancellationToken)
    {
        await accountVerificationService.VerifyOneTimeCodeAsync(request, cancellationToken);
        return NoContent();
    }
}
