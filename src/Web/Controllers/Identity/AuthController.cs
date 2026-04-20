using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Application.Identity.AccountVerification;
using ArtsakhApp.Application.Identity.AccountVerification.Models.Commands;
using ArtsakhApp.Application.Identity.Auth;
using ArtsakhApp.Application.Identity.Auth.Models.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class AuthController(
    IAuthService authService,
    IAccountVerificationService accountVerificationService) : ApiControllerBase
{
    [HttpPost("validate-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidatePassword([FromBody] ValidatePasswordCommand request, CancellationToken cancellationToken)
    {
        await authService.ValidateCurrentPasswordAsync(request, cancellationToken);
        return Ok();
    }

    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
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
    [ProducesResponseType(typeof(Result<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyOneTimeCode([FromBody] VerifyCodeCommand request, CancellationToken cancellationToken)
    {
        var result = await accountVerificationService.VerifyOneTimeCodeAsync(request, cancellationToken);
        return Ok(result);
    }
}
